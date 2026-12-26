using System.Globalization;
using CyberAus.Assurance.Processes;
using CyberAus.Assurance.Verification;
using Docker.DotNet;
using Docker.DotNet.Models;

namespace CyberAus.Assurance.Containers;

/// <summary>
/// Observes Docker container state, configuration, security, health, mounts
/// and effective identity.
/// </summary>
/// <remarks>
/// Configured and effective state are observed from separate sources: the
/// configured user comes from container inspection, the effective identity
/// from the init process inside the container. A missing container surfaces
/// the Docker client's not-found exception and an unavailable runtime
/// surfaces a connection failure; neither becomes an empty or safe default.
/// Linux hosts only are claimed.
/// </remarks>
public sealed class ContainerInspector : IDisposable
{
    private static readonly TimeSpan HealthPollInterval = TimeSpan.FromMilliseconds(500);

    private readonly IDockerClient _client;
    private readonly bool _ownsClient;

    /// <summary>
    /// Creates an inspector that connects to the Docker daemon named by
    /// <c>DOCKER_HOST</c>, or the default local socket.
    /// </summary>
    public ContainerInspector()
    {
        string? host = Environment.GetEnvironmentVariable("DOCKER_HOST");
        var endpoint = new Uri(string.IsNullOrWhiteSpace(host) ? "unix:///var/run/docker.sock" : host);
        _client = new DockerClientConfiguration(endpoint).CreateClient();
        _ownsClient = true;
    }

    /// <summary>
    /// Creates an inspector over an existing client, which the caller keeps ownership of.
    /// </summary>
    /// <param name="client">Docker client to use.</param>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> is null.</exception>
    public ContainerInspector(IDockerClient client)
    {
        ArgumentNullException.ThrowIfNull(client);
        _client = client;
    }

    /// <summary>
    /// Releases the Docker client when this inspector created it.
    /// </summary>
    public void Dispose()
    {
        if (_ownsClient)
        {
            _client.Dispose();
        }
    }

    /// <summary>
    /// Observes identity, image, configured user and lifecycle of a container.
    /// </summary>
    /// <param name="nameOrId">Container name or identifier.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>The observed container information.</returns>
    /// <exception cref="ArgumentException"><paramref name="nameOrId"/> is null, empty or whitespace.</exception>
    /// <exception cref="DockerContainerNotFoundException">No such container exists.</exception>
    /// <exception cref="HttpRequestException">The Docker runtime is unavailable.</exception>
    public async Task<ContainerInformation> GetContainerAsync(string nameOrId, CancellationToken cancellationToken = default)
    {
        ContainerInspectResponse response = await InspectAsync(nameOrId, cancellationToken).ConfigureAwait(false);
        string? user = string.IsNullOrWhiteSpace(response.Config?.User) ? null : response.Config.User;
        DateTimeOffset? started = ParseTime(response.State?.StartedAt);
        return new ContainerInformation(
            response.ID,
            response.Name.TrimStart('/'),
            string.IsNullOrWhiteSpace(response.Config?.Image) ? response.Image : response.Config.Image,
            response.Image,
            user,
            MapState(response.State?.Status),
            new DateTimeOffset(DateTime.SpecifyKind(response.Created, DateTimeKind.Utc)),
            started,
            (int)response.RestartCount);
    }

    /// <summary>
    /// Observes the security configuration of a container.
    /// </summary>
    /// <param name="containerId">Container name or identifier.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>The observed security settings.</returns>
    /// <inheritdoc cref="GetContainerAsync" path="/exception"/>
    public async Task<ContainerSecurity> GetSecurityAsync(string containerId, CancellationToken cancellationToken = default)
    {
        ContainerInspectResponse response = await InspectAsync(containerId, cancellationToken).ConfigureAwait(false);
        HostConfig host = response.HostConfig ?? throw new InvalidOperationException("The runtime returned no host configuration.");
        string[] options = host.SecurityOpt?.ToArray() ?? [];
        bool noNewPrivileges = options.Any(o =>
            o.StartsWith("no-new-privileges", StringComparison.Ordinal)
            && !o.EndsWith("=false", StringComparison.Ordinal)
            && !o.EndsWith(":false", StringComparison.Ordinal));
        return new ContainerSecurity(
            host.Privileged,
            host.ReadonlyRootfs,
            noNewPrivileges,
            host.CapAdd?.ToArray() ?? [],
            host.CapDrop?.ToArray() ?? [],
            options,
            string.Equals(host.NetworkMode, "host", StringComparison.Ordinal),
            string.Equals(host.PidMode, "host", StringComparison.Ordinal));
    }

    /// <summary>
    /// Establishes the identity a container's main process actually runs as.
    /// </summary>
    /// <param name="containerId">Container name or identifier.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>
    /// The effective identity of the container's init process, read from
    /// <c>/proc/1/status</c> inside the container. It can differ from the
    /// configured user when an entrypoint changes identity.
    /// </returns>
    /// <exception cref="InvalidOperationException">The identity could not be established; a configured user is never substituted.</exception>
    /// <inheritdoc cref="GetContainerAsync" path="/exception"/>
    public async Task<ProcessIdentity> GetEffectiveUserAsync(string containerId, CancellationToken cancellationToken = default)
    {
        ThrowIfInvalid(containerId);
        string status = await ExecAsync(containerId, ["cat", "/proc/1/status"], cancellationToken).ConfigureAwait(false);
        uint[]? uids = ReadIds(status, "Uid");
        uint[]? gids = ReadIds(status, "Gid");
        if (uids is null || gids is null)
        {
            throw new InvalidOperationException("The effective identity could not be established: /proc/1/status has no usable Uid or Gid.");
        }

        uint[] groupIds = ReadIds(status, "Groups") ?? [];
        uint uid = uids[1];
        uint gid = gids[1];
        Dictionary<uint, string> users = await ReadNamesAsync(containerId, "/etc/passwd", cancellationToken).ConfigureAwait(false);
        Dictionary<uint, string> groupNames = await ReadNamesAsync(containerId, "/etc/group", cancellationToken).ConfigureAwait(false);
        string[] groups = groupIds.Prepend(gid).Distinct()
            .Select(g => groupNames.TryGetValue(g, out string? n) ? n : g.ToString(CultureInfo.InvariantCulture))
            .ToArray();
        return new ProcessIdentity(users.GetValueOrDefault(uid), uid, gid, groups, uid == 0);
    }

    /// <summary>
    /// Observes the health of a container.
    /// </summary>
    /// <param name="containerId">Container name or identifier.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>The observed health; <see cref="HealthStatus.None"/> when no check is configured.</returns>
    /// <inheritdoc cref="GetContainerAsync" path="/exception"/>
    public async Task<ContainerHealth> GetHealthAsync(string containerId, CancellationToken cancellationToken = default)
    {
        ContainerInspectResponse response = await InspectAsync(containerId, cancellationToken).ConfigureAwait(false);
        Health? health = response.State?.Health;
        if (health is null)
        {
            return new ContainerHealth(HealthStatus.None, 0, null, isConfigured: false);
        }

        HealthStatus status = health.Status switch
        {
            "starting" => HealthStatus.Starting,
            "healthy" => HealthStatus.Healthy,
            "unhealthy" => HealthStatus.Unhealthy,
            "none" => HealthStatus.None,
            _ => HealthStatus.Unknown
        };
        DateTimeOffset? lastChecked = health.Log is { Count: > 0 } ? new DateTimeOffset(DateTime.SpecifyKind(health.Log[^1].End, DateTimeKind.Utc)) : null;
        return new ContainerHealth(status, (int)health.FailingStreak, lastChecked, isConfigured: status != HealthStatus.None);
    }

    /// <summary>
    /// Waits until a container reports healthy.
    /// </summary>
    /// <param name="containerId">Container name or identifier.</param>
    /// <param name="timeout">Maximum time to wait.</param>
    /// <param name="cancellationToken">Token that cancels the wait.</param>
    /// <returns>The first healthy observation.</returns>
    /// <exception cref="InvalidOperationException">No health check is configured, so health can never be reached.</exception>
    /// <exception cref="TimeoutException">The container did not become healthy within the timeout.</exception>
    /// <exception cref="OperationCanceledException">The wait was cancelled.</exception>
    /// <inheritdoc cref="GetContainerAsync" path="/exception"/>
    public Task<ContainerHealth> WaitForHealthAsync(string containerId, TimeSpan timeout, CancellationToken cancellationToken = default)
    {
        ThrowIfInvalid(containerId);
        return Condition.WaitAsync(
            async ct =>
            {
                ContainerHealth health = await GetHealthAsync(containerId, ct).ConfigureAwait(false);
                return health.IsConfigured
                    ? health
                    : throw new InvalidOperationException("The container has no health check, so it can never report healthy.");
            },
            health => health.Status == HealthStatus.Healthy,
            timeout,
            HealthPollInterval,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Observes the mounts of a container.
    /// </summary>
    /// <param name="containerId">Container name or identifier.</param>
    /// <param name="cancellationToken">Token that cancels the request.</param>
    /// <returns>The mounts; an empty list means the container genuinely has none.</returns>
    /// <inheritdoc cref="GetContainerAsync" path="/exception"/>
    public async Task<IReadOnlyList<ContainerMount>> GetMountsAsync(string containerId, CancellationToken cancellationToken = default)
    {
        ContainerInspectResponse response = await InspectAsync(containerId, cancellationToken).ConfigureAwait(false);
        return (response.Mounts ?? [])
            .Select(m => new ContainerMount(
                string.IsNullOrWhiteSpace(m.Source) ? m.Name ?? m.Destination : m.Source,
                m.Destination,
                m.Type,
                isReadOnly: !m.RW))
            .ToArray();
    }

    private static void ThrowIfInvalid(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("The container name or id must not be null, empty or whitespace.", nameof(id));
        }
    }

    private Task<ContainerInspectResponse> InspectAsync(string id, CancellationToken cancellationToken)
    {
        ThrowIfInvalid(id);
        return _client.Containers.InspectContainerAsync(id, cancellationToken);
    }

    private static DateTimeOffset? ParseTime(string? value) =>
        DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out DateTimeOffset parsed)
        && parsed.Year > 1
            ? parsed
            : null;

    private static ContainerState MapState(string? status) => status switch
    {
        "created" => ContainerState.Created,
        "restarting" => ContainerState.Restarting,
        "running" => ContainerState.Running,
        "paused" => ContainerState.Paused,
        "dead" => ContainerState.Dead,
        "exited" => ContainerState.Exited,
        "removing" => ContainerState.Removing,
        _ => ContainerState.Unknown
    };

    private async Task<string> ExecAsync(string containerId, string[] command, CancellationToken cancellationToken)
    {
        var exec = await _client.Exec.ExecCreateContainerAsync(
            containerId,
            new ContainerExecCreateParameters { Cmd = command, AttachStdout = true, AttachStderr = true },
            cancellationToken).ConfigureAwait(false);
        using MultiplexedStream stream = await _client.Exec.StartAndAttachContainerExecAsync(exec.ID, tty: false, cancellationToken).ConfigureAwait(false);
        (string stdout, string _) = await stream.ReadOutputToEndAsync(cancellationToken).ConfigureAwait(false);
        ContainerExecInspectResponse result = await _client.Exec.InspectContainerExecAsync(exec.ID, cancellationToken).ConfigureAwait(false);
        return result.ExitCode == 0
            ? stdout
            : throw new InvalidOperationException($"'{command[0]}' exited with code {result.ExitCode} inside the container.");
    }

    // Names are best effort: an unreadable file leaves numeric identifiers, never a guessed name.
    private async Task<Dictionary<uint, string>> ReadNamesAsync(string containerId, string file, CancellationToken cancellationToken)
    {
        var names = new Dictionary<uint, string>();
        string content;
        try
        {
            content = await ExecAsync(containerId, ["cat", file], cancellationToken).ConfigureAwait(false);
        }
        catch (InvalidOperationException)
        {
            return names;
        }

        foreach (string line in content.Split('\n'))
        {
            string[] parts = line.Split(':');
            if (parts.Length >= 3 && uint.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out uint id))
            {
                names.TryAdd(id, parts[0]);
            }
        }

        return names;
    }

    private static uint[]? ReadIds(string status, string key)
    {
        string? line = status.Split('\n').FirstOrDefault(l => l.StartsWith(key + ":", StringComparison.Ordinal));
        if (line is null)
        {
            return null;
        }

        string[] fields = line[(key.Length + 1)..].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        uint[] ids = new uint[fields.Length];
        for (int i = 0; i < fields.Length; i++)
        {
            if (!uint.TryParse(fields[i], NumberStyles.None, CultureInfo.InvariantCulture, out ids[i]))
            {
                return null;
            }
        }

        return key == "Groups" || ids.Length >= 2 ? ids : null;
    }
}
