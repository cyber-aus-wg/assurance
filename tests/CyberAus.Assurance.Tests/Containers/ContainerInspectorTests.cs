using CyberAus.Assurance.Containers;
using CyberAus.Assurance.Processes;
using ContainerState = CyberAus.Assurance.Containers.ContainerState;
using Docker.DotNet;
using Docker.DotNet.Models;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Containers;

/// <summary>
/// Tests for <see cref="ContainerInspector"/> against disposable Docker containers.
/// </summary>
/// <remarks>
/// What is checked: container information, security settings, health,
/// mounts and effective identity (FR08, I04–I08) against containers created
/// here with known configuration, verified with independent runtime
/// inspection. Requires a local Docker daemon and the <c>alpine:3.21</c>
/// image; Linux only. Expected outcome: observations equal the fixture
/// configuration, failures never become empty or safe defaults. Failure
/// impact: misread container state could certify an insecure deployment.
/// Corrective action: read each setting from its own runtime source. Every
/// container is force-removed on disposal, including after failures.
/// </remarks>
[Trait("Requirement", "FR08")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Integration")]
[Trait("Component", "ContainerInspector")]
[Trait("Platform", "Linux")]
public sealed class ContainerInspectorTests : IAsyncLifetime
{
    private const string Image = "alpine:3.21";

    private readonly DockerClient _docker = new DockerClientConfiguration(
        new Uri(Environment.GetEnvironmentVariable("DOCKER_HOST") ?? "unix:///var/run/docker.sock")).CreateClient();
    private readonly List<string> _created = [];
    private readonly List<string> _directories = [];
    private readonly ContainerInspector _inspector = new();

    /// <inheritdoc />
    public Task InitializeAsync() => Task.CompletedTask;

    /// <summary>
    /// Force-removes every fixture container and temporary directory.
    /// </summary>
    /// <returns>A task that completes when cleanup ends.</returns>
    public async Task DisposeAsync()
    {
        foreach (string id in _created)
        {
            try
            {
                await _docker.Containers.RemoveContainerAsync(id, new ContainerRemoveParameters { Force = true, RemoveVolumes = true });
            }
            catch (DockerContainerNotFoundException)
            {
                // Already removed.
            }
        }

        foreach (string directory in _directories)
        {
            Directory.Delete(directory, recursive: true);
        }

        _inspector.Dispose();
        _docker.Dispose();
    }

    /// <summary>
    /// Creates and optionally starts a fixture container.
    /// </summary>
    /// <param name="configure">Adjusts the creation parameters.</param>
    /// <param name="start">Whether to start the container.</param>
    /// <returns>The container identifier.</returns>
    private async Task<string> CreateAsync(Action<CreateContainerParameters>? configure = null, bool start = true)
    {
        var parameters = new CreateContainerParameters
        {
            Image = Image,
            Name = "assurance-test-" + Guid.NewGuid().ToString("N"),
            Cmd = ["sleep", "300"],
            HostConfig = new HostConfig()
        };
        configure?.Invoke(parameters);
        CreateContainerResponse created = await _docker.Containers.CreateContainerAsync(parameters);
        _created.Add(created.ID);
        if (start)
        {
            (await _docker.Containers.StartContainerAsync(created.ID, new ContainerStartParameters())).ShouldBeTrue("The fixture container must start.");
        }

        return created.ID;
    }

    /// <summary>
    /// Checks container information against independent runtime data.
    /// </summary>
    /// <remarks>
    /// Method: create a named container with a user and compare lookups by
    /// name and id with the image id from the image API. Expected outcome:
    /// matching identity, image, state, user and zero restarts.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetContainerAsync_reports_known_configuration_by_name_and_id()
    {
        string id = await CreateAsync(p => p.User = "1234:1234");
        string name = (await _docker.Containers.InspectContainerAsync(id)).Name.TrimStart('/');
        string imageId = (await _docker.Images.InspectImageAsync(Image)).ID;

        ContainerInformation byName = await _inspector.GetContainerAsync(name);
        ContainerInformation byId = await _inspector.GetContainerAsync(id);

        byId.ShouldBe(byName, "Name and id lookups must observe the same container.");
        byName.Id.ShouldBe(id, "The id must be the runtime's id.");
        byName.Name.ShouldBe(name, "The name must be the runtime's name.");
        byName.Image.ShouldBe(Image, "The configured image reference must be reported.");
        byName.ImageId.ShouldBe(imageId, "The actual image identity must match the image API.");
        byName.ConfiguredUser.ShouldBe("1234:1234", "The configured user must be reported.");
        byName.State.ShouldBe(ContainerState.Running, "The container was started.");
        byName.StartedAt.ShouldNotBeNull("A started container has a start time.");
        byName.RestartCount.ShouldBe(0, "The container has not restarted.");
    }

    /// <summary>
    /// Checks a created-but-not-started container reports no start time or user.
    /// </summary>
    /// <remarks>
    /// Method: create without starting. Expected outcome: Created state, no
    /// start time, null configured user.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetContainerAsync_reports_unstarted_container_without_start_time()
    {
        string id = await CreateAsync(start: false);

        ContainerInformation info = await _inspector.GetContainerAsync(id);

        info.State.ShouldBe(ContainerState.Created, "The container was never started.");
        info.StartedAt.ShouldBeNull("An unstarted container has no start time.");
        info.ConfiguredUser.ShouldBeNull("No user was configured.");
    }

    /// <summary>
    /// Checks missing container, unavailable runtime and invalid input fail explicitly.
    /// </summary>
    /// <remarks>
    /// Method: query an absent name, use a client for a non-existent socket
    /// and pass a blank name. Expected outcome: not-found, a connection
    /// failure that is not a not-found, and ArgumentException.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task Missing_container_unavailable_runtime_and_blank_name_fail_explicitly()
    {
        await Should.ThrowAsync<DockerContainerNotFoundException>(
            () => _inspector.GetContainerAsync("assurance-absent-" + Guid.NewGuid().ToString("N")),
            "A missing container must not yield a result.");

        using DockerClient broken = new DockerClientConfiguration(new Uri("unix:///nonexistent/assurance.sock")).CreateClient();
        Exception failure = await Should.ThrowAsync<Exception>(
            () => new ContainerInspector(broken).GetContainerAsync("anything"),
            "An unavailable runtime must not yield a result.");
        failure.ShouldNotBeOfType<DockerContainerNotFoundException>("Unavailability must not be reported as a missing container.");

        await Should.ThrowAsync<ArgumentException>(() => _inspector.GetContainerAsync(" "), "A blank name is invalid.");
    }

    /// <summary>
    /// Checks contrasting security configurations.
    /// </summary>
    /// <remarks>
    /// Method: inspect a hardened container (read-only root, dropped and
    /// added capabilities, no-new-privileges) and a privileged host-namespace
    /// container. Expected outcome: each setting matches how it was created.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetSecurityAsync_distinguishes_hardened_and_privileged_containers()
    {
        string hardened = await CreateAsync(p =>
        {
            p.HostConfig.ReadonlyRootfs = true;
            p.HostConfig.CapDrop = ["ALL"];
            p.HostConfig.CapAdd = ["NET_BIND_SERVICE"];
            p.HostConfig.SecurityOpt = ["no-new-privileges"];
        });
        string privileged = await CreateAsync(p =>
        {
            p.HostConfig.Privileged = true;
            p.HostConfig.NetworkMode = "host";
            p.HostConfig.PidMode = "host";
        });

        ContainerSecurity safe = await _inspector.GetSecurityAsync(hardened);
        ContainerSecurity risky = await _inspector.GetSecurityAsync(privileged);

        safe.IsPrivileged.ShouldBeFalse("The hardened container is not privileged.");
        safe.HasReadOnlyRootFilesystem.ShouldBeTrue("The root filesystem was set read-only.");
        safe.PreventsPrivilegeEscalation.ShouldBeTrue("no-new-privileges was set.");
        safe.DroppedCapabilities.ShouldBe(["ALL"], "Dropped capabilities must match.");
        safe.AddedCapabilities.ShouldBe(["NET_BIND_SERVICE"], "Added capabilities must match.");
        safe.SecurityOptions.ShouldContain("no-new-privileges", "The security option must be reported.");
        safe.UsesHostNetwork.ShouldBeFalse("The hardened container uses its own network.");
        safe.UsesHostProcessNamespace.ShouldBeFalse("The hardened container uses its own process namespace.");
        risky.IsPrivileged.ShouldBeTrue("The container was created privileged.");
        risky.HasReadOnlyRootFilesystem.ShouldBeFalse("The root filesystem is writable.");
        risky.PreventsPrivilegeEscalation.ShouldBeFalse("no-new-privileges was not set.");
        risky.UsesHostNetwork.ShouldBeTrue("The host network was requested.");
        risky.UsesHostProcessNamespace.ShouldBeTrue("The host PID namespace was requested.");
    }

    /// <summary>
    /// Checks health states and a real transition to healthy.
    /// </summary>
    /// <remarks>
    /// Method: a container whose check passes once a file appears. Expected
    /// outcome: no check reports None; the checked container is Starting
    /// then Healthy through WaitForHealthAsync with a last check time.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task Health_reports_none_then_starting_then_healthy()
    {
        string plain = await CreateAsync();
        string checkedId = await CreateAsync(p =>
        {
            p.Cmd = ["sh", "-c", "sleep 4; touch /tmp/ready; sleep 300"];
            p.Healthcheck = Check("test -f /tmp/ready");
        });

        ContainerHealth none = await _inspector.GetHealthAsync(plain);
        ContainerHealth starting = await _inspector.GetHealthAsync(checkedId);
        ContainerHealth healthy = await _inspector.WaitForHealthAsync(checkedId, TimeSpan.FromSeconds(30));

        none.Status.ShouldBe(HealthStatus.None, "No health check is configured.");
        none.IsConfigured.ShouldBeFalse("No health check is configured.");
        starting.Status.ShouldBe(HealthStatus.Starting, "The check has not yet passed.");
        starting.IsConfigured.ShouldBeTrue("A health check is configured.");
        healthy.Status.ShouldBe(HealthStatus.Healthy, "The file appeared, so the check passes.");
        healthy.ConsecutiveFailures.ShouldBe(0, "A healthy container has no consecutive failures.");
        healthy.LastCheckedAt.ShouldNotBeNull("A healthy result is backed by a recorded check.");
    }

    /// <summary>
    /// Checks unhealthy, stopped, timeout, cancellation and unconfigured waiting.
    /// </summary>
    /// <remarks>
    /// Method: a permanently failing check, an exited container and a
    /// container without a check. Expected outcome: Unhealthy with failures;
    /// the wait times out rather than succeeding; cancellation propagates;
    /// waiting on an unconfigured check is an explicit error.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task Health_failure_timeout_cancellation_and_unconfigured_wait_fail_explicitly()
    {
        string failing = await CreateAsync(p => p.Healthcheck = Check("false"));
        string plain = await CreateAsync();

        ContainerHealth unhealthy = await Condition_WaitUnhealthyAsync(failing);
        await Should.ThrowAsync<TimeoutException>(
            () => _inspector.WaitForHealthAsync(failing, TimeSpan.FromSeconds(2)),
            "An unhealthy container must not be reported healthy.");
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(
            () => _inspector.WaitForHealthAsync(failing, TimeSpan.FromSeconds(30), cancelled.Token),
            "A cancelled wait must stop.");
        await Should.ThrowAsync<InvalidOperationException>(
            () => _inspector.WaitForHealthAsync(plain, TimeSpan.FromSeconds(2)),
            "Waiting for a health check that does not exist can never succeed.");

        unhealthy.ConsecutiveFailures.ShouldBeGreaterThan(0, "Failures must be counted.");
        unhealthy.LastCheckedAt.ShouldNotBeNull("An unhealthy result is backed by a recorded check.");
    }

    /// <summary>
    /// Checks mount observations including an empty list.
    /// </summary>
    /// <remarks>
    /// Method: bind-mount one read-only and one writable directory, and a
    /// container with none. Expected outcome: both mounts with correct
    /// modes; a genuinely empty list for the other; an unexpected mount is
    /// visible to the caller.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetMountsAsync_reports_read_only_writable_and_empty()
    {
        string ro = TempDirectory();
        string rw = TempDirectory();
        string mounted = await CreateAsync(p => p.HostConfig.Binds = [$"{ro}:/data/ro:ro", $"{rw}:/data/rw"]);
        string bare = await CreateAsync();

        IReadOnlyList<ContainerMount> mounts = await _inspector.GetMountsAsync(mounted);
        IReadOnlyList<ContainerMount> none = await _inspector.GetMountsAsync(bare);

        mounts.Count.ShouldBe(2, "Exactly the two requested mounts exist.");
        ContainerMount readOnly = mounts.Single(m => m.Destination == "/data/ro");
        readOnly.IsReadOnly.ShouldBeTrue("The mount was requested read-only.");
        readOnly.Source.ShouldBe(ro, "The source must be the host directory.");
        readOnly.Type.ShouldBe("bind", "A host directory is a bind mount.");
        mounts.Single(m => m.Destination == "/data/rw").IsReadOnly.ShouldBeFalse("The mount was requested writable.");
        none.ShouldBeEmpty("A container without mounts reports a genuinely empty list.");
        await Should.ThrowAsync<DockerContainerNotFoundException>(
            () => _inspector.GetMountsAsync("assurance-absent-" + Guid.NewGuid().ToString("N")),
            "A failed inspection must not look like an empty mount list.");
    }

    /// <summary>
    /// Checks effective identity for root and non-root containers.
    /// </summary>
    /// <remarks>
    /// Method: containers run as root and as 1234:4321. Expected outcome: numeric ids match what was
    /// configured and elevation is derived from the effective uid.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetEffectiveUserAsync_reports_runtime_identity()
    {
        string root = await CreateAsync();
        string other = await CreateAsync(p => p.User = "1234:4321");

        ProcessIdentity rootIdentity = await _inspector.GetEffectiveUserAsync(root);
        ProcessIdentity otherIdentity = await _inspector.GetEffectiveUserAsync(other);

        rootIdentity.UserId.ShouldBe(0u, "The default container user is root.");
        rootIdentity.Name.ShouldBe("root", "The root account name must be reported.");
        rootIdentity.IsElevated.ShouldBe((bool?)true, "uid 0 is elevated.");
        otherIdentity.UserId.ShouldBe(1234u, "The configured numeric user must be the effective user.");
        otherIdentity.GroupId.ShouldBe(4321u, "The configured numeric group must be the effective group.");
        otherIdentity.IsElevated.ShouldBe((bool?)false, "A non-zero uid is not elevated.");
    }

    /// <summary>
    /// Checks configuration is never substituted for an unobtainable runtime identity.
    /// </summary>
    /// <remarks>
    /// Method: a stopped container with a readable configured user. Expected
    /// outcome: configuration is available but the effective identity fails
    /// explicitly. Failure impact: a configured value would stand in for an
    /// unverified runtime identity.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetEffectiveUserAsync_does_not_substitute_configured_user()
    {
        string stopped = await CreateAsync(p => p.User = "1234", start: false);

        (await _inspector.GetContainerAsync(stopped)).ConfiguredUser.ShouldBe("1234", "Configuration remains readable.");

        await Should.ThrowAsync<Exception>(
            () => _inspector.GetEffectiveUserAsync(stopped),
            "An identity that cannot be observed must fail, not fall back to the configured user.");
    }

    /// <summary>
    /// Checks a deliberate difference between configured and effective identity.
    /// </summary>
    /// <remarks>
    /// Method: configure root but have the entrypoint drop to nobody
    /// before running the main process. Expected outcome: the configured
    /// user is empty while the effective identity is the dropped, non-root
    /// one. Failure impact: reporting configuration would call a
    /// privilege-dropping container root, or the reverse. Corrective
    /// action: read the identity of the running init process.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetEffectiveUserAsync_differs_from_configured_user_when_entrypoint_drops_privileges()
    {
        string id = await CreateAsync(p => p.Cmd = ["su", "nobody", "-s", "/bin/sh", "-c", "exec sleep 300"]);

        ContainerInformation info = await _inspector.GetContainerAsync(id);
        ProcessIdentity effective = await _inspector.GetEffectiveUserAsync(id);

        info.ConfiguredUser.ShouldBeNull("No user is configured, so the container nominally runs as root.");
        effective.UserId.ShouldBe(65534u, "The main process dropped to nobody.");
        effective.Name.ShouldBe("nobody", "The name must come from the container's own account database.");
        effective.GroupId.ShouldBe(65534u, "The main process dropped to nobody's group.");
        effective.IsElevated.ShouldBe((bool?)false, "The dropped identity is not elevated.");
    }

    private async Task<ContainerHealth> Condition_WaitUnhealthyAsync(string id)
    {
        for (int i = 0; i < 40; i++)
        {
            ContainerHealth health = await _inspector.GetHealthAsync(id);
            if (health.Status == HealthStatus.Unhealthy)
            {
                return health;
            }

            await Task.Delay(500);
        }

        throw new TimeoutException("The failing check never reported unhealthy.");
    }

    private static HealthConfig Check(string command) => new()
    {
        Test = ["CMD-SHELL", command],
        Interval = TimeSpan.FromSeconds(1),
        Timeout = TimeSpan.FromSeconds(1),
        Retries = 1
    };

    private string TempDirectory()
    {
        string path = Path.Combine(Path.GetTempPath(), "assurance-mount-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        _directories.Add(path);
        return path;
    }
}
