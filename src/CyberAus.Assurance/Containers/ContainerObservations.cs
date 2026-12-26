namespace CyberAus.Assurance.Containers;

/// <summary>
/// Lifecycle state observed for a container.
/// </summary>
public enum ContainerState
{
    /// <summary>The container has been created but not started.</summary>
    Created,

    /// <summary>The container is restarting.</summary>
    Restarting,

    /// <summary>The container is running.</summary>
    Running,

    /// <summary>The container is paused.</summary>
    Paused,

    /// <summary>The container is dead.</summary>
    Dead,

    /// <summary>The container has exited.</summary>
    Exited,

    /// <summary>The container is being removed.</summary>
    Removing,

    /// <summary>The observed status is not recognised.</summary>
    Unknown
}

/// <summary>
/// Health state observed for a container.
/// </summary>
public enum HealthStatus
{
    /// <summary>The health check is starting.</summary>
    Starting,

    /// <summary>The container is healthy.</summary>
    Healthy,

    /// <summary>The container is unhealthy.</summary>
    Unhealthy,

    /// <summary>No health check is configured.</summary>
    None,

    /// <summary>The observed health state is not recognised.</summary>
    Unknown
}

/// <summary>
/// Information observed for a container.
/// </summary>
public sealed record ContainerInformation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContainerInformation"/> class.
    /// </summary>
    /// <param name="id">Docker container identifier.</param>
    /// <param name="name">Container name.</param>
    /// <param name="image">Configured image reference.</param>
    /// <param name="imageId">Actual image identity.</param>
    /// <param name="configuredUser">Configured execution identity.</param>
    /// <param name="state">Observed lifecycle state.</param>
    /// <param name="createdAt">Creation timestamp.</param>
    /// <param name="startedAt">Most recent start time where available.</param>
    /// <param name="restartCount">Recorded number of restarts.</param>
    /// <exception cref="ArgumentException">A required identifier is null, empty or whitespace.</exception>
    public ContainerInformation(
        string id,
        string name,
        string image,
        string imageId,
        string? configuredUser,
        ContainerState state,
        DateTimeOffset createdAt,
        DateTimeOffset? startedAt,
        int restartCount)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            throw new ArgumentException("The container id must not be null, empty or whitespace.", nameof(id));
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("The container name must not be null, empty or whitespace.", nameof(name));
        }

        if (string.IsNullOrWhiteSpace(image))
        {
            throw new ArgumentException("The image reference must not be null, empty or whitespace.", nameof(image));
        }

        if (string.IsNullOrWhiteSpace(imageId))
        {
            throw new ArgumentException("The image identity must not be null, empty or whitespace.", nameof(imageId));
        }

        Id = id;
        Name = name;
        Image = image;
        ImageId = imageId;
        ConfiguredUser = configuredUser;
        State = state;
        CreatedAt = createdAt;
        StartedAt = startedAt;
        RestartCount = restartCount;
    }

    /// <summary>
    /// Gets the Docker container identifier.
    /// </summary>
    public string Id { get; }

    /// <summary>
    /// Gets the container name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the configured image reference.
    /// </summary>
    public string Image { get; }

    /// <summary>
    /// Gets the actual image identity.
    /// </summary>
    public string ImageId { get; }

    /// <summary>
    /// Gets the configured execution identity.
    /// </summary>
    public string? ConfiguredUser { get; }

    /// <summary>
    /// Gets the observed lifecycle state.
    /// </summary>
    public ContainerState State { get; }

    /// <summary>
    /// Gets the creation timestamp.
    /// </summary>
    public DateTimeOffset CreatedAt { get; }

    /// <summary>
    /// Gets the most recent start time where available.
    /// </summary>
    public DateTimeOffset? StartedAt { get; }

    /// <summary>
    /// Gets the recorded number of restarts.
    /// </summary>
    public int RestartCount { get; }
}

/// <summary>
/// Security settings observed for a container.
/// </summary>
public sealed record ContainerSecurity
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContainerSecurity"/> class.
    /// </summary>
    /// <param name="isPrivileged">Privileged execution setting.</param>
    /// <param name="hasReadOnlyRootFilesystem">Root filesystem write restriction.</param>
    /// <param name="preventsPrivilegeEscalation">Observed no-new-privileges setting.</param>
    /// <param name="addedCapabilities">Explicit capability additions.</param>
    /// <param name="droppedCapabilities">Explicit capability removals.</param>
    /// <param name="securityOptions">Applied security options.</param>
    /// <param name="usesHostNetwork">Whether the host network namespace is shared.</param>
    /// <param name="usesHostProcessNamespace">Whether the host process namespace is shared.</param>
    /// <exception cref="ArgumentNullException">A collection argument is null.</exception>
    public ContainerSecurity(
        bool isPrivileged,
        bool hasReadOnlyRootFilesystem,
        bool preventsPrivilegeEscalation,
        IReadOnlyList<string> addedCapabilities,
        IReadOnlyList<string> droppedCapabilities,
        IReadOnlyList<string> securityOptions,
        bool usesHostNetwork,
        bool usesHostProcessNamespace)
    {
        ArgumentNullException.ThrowIfNull(addedCapabilities);
        ArgumentNullException.ThrowIfNull(droppedCapabilities);
        ArgumentNullException.ThrowIfNull(securityOptions);
        IsPrivileged = isPrivileged;
        HasReadOnlyRootFilesystem = hasReadOnlyRootFilesystem;
        PreventsPrivilegeEscalation = preventsPrivilegeEscalation;
        AddedCapabilities = addedCapabilities.ToArray();
        DroppedCapabilities = droppedCapabilities.ToArray();
        SecurityOptions = securityOptions.ToArray();
        UsesHostNetwork = usesHostNetwork;
        UsesHostProcessNamespace = usesHostProcessNamespace;
    }

    /// <summary>
    /// Gets the privileged execution setting.
    /// </summary>
    public bool IsPrivileged { get; }

    /// <summary>
    /// Gets the root filesystem write restriction.
    /// </summary>
    public bool HasReadOnlyRootFilesystem { get; }

    /// <summary>
    /// Gets the observed no-new-privileges setting.
    /// </summary>
    public bool PreventsPrivilegeEscalation { get; }

    /// <summary>
    /// Gets the explicit capability additions.
    /// </summary>
    public IReadOnlyList<string> AddedCapabilities { get; }

    /// <summary>
    /// Gets the explicit capability removals.
    /// </summary>
    public IReadOnlyList<string> DroppedCapabilities { get; }

    /// <summary>
    /// Gets the applied security options.
    /// </summary>
    public IReadOnlyList<string> SecurityOptions { get; }

    /// <summary>
    /// Gets whether the host network namespace is shared.
    /// </summary>
    public bool UsesHostNetwork { get; }

    /// <summary>
    /// Gets whether the host process namespace is shared.
    /// </summary>
    public bool UsesHostProcessNamespace { get; }

    /// <summary>
    /// Determines whether another security observation has the same values.
    /// </summary>
    /// <param name="other">Observation to compare.</param>
    /// <returns><see langword="true"/> when all values, including lists, are equal.</returns>
    public bool Equals(ContainerSecurity? other)
        => other is not null
           && IsPrivileged == other.IsPrivileged
           && HasReadOnlyRootFilesystem == other.HasReadOnlyRootFilesystem
           && PreventsPrivilegeEscalation == other.PreventsPrivilegeEscalation
           && UsesHostNetwork == other.UsesHostNetwork
           && UsesHostProcessNamespace == other.UsesHostProcessNamespace
           && AddedCapabilities.SequenceEqual(other.AddedCapabilities)
           && DroppedCapabilities.SequenceEqual(other.DroppedCapabilities)
           && SecurityOptions.SequenceEqual(other.SecurityOptions);

    /// <summary>
    /// Returns a hash code consistent with value equality.
    /// </summary>
    /// <returns>A hash code for this observation.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(IsPrivileged);
        hash.Add(HasReadOnlyRootFilesystem);
        hash.Add(PreventsPrivilegeEscalation);
        hash.Add(UsesHostNetwork);
        hash.Add(UsesHostProcessNamespace);
        foreach (string value in AddedCapabilities)
        {
            hash.Add(value);
        }

        foreach (string value in DroppedCapabilities)
        {
            hash.Add(value);
        }

        foreach (string value in SecurityOptions)
        {
            hash.Add(value);
        }

        return hash.ToHashCode();
    }
}

/// <summary>
/// A mount observed for a container.
/// </summary>
public sealed record ContainerMount
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContainerMount"/> class.
    /// </summary>
    /// <param name="source">Mount source.</param>
    /// <param name="destination">Destination inside the container.</param>
    /// <param name="type">Mount type.</param>
    /// <param name="isReadOnly">Whether the mount is read-only.</param>
    /// <exception cref="ArgumentException">A required value is null, empty or whitespace.</exception>
    public ContainerMount(string source, string destination, string type, bool isReadOnly)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            throw new ArgumentException("The mount source must not be null, empty or whitespace.", nameof(source));
        }

        if (string.IsNullOrWhiteSpace(destination))
        {
            throw new ArgumentException("The mount destination must not be null, empty or whitespace.", nameof(destination));
        }

        if (string.IsNullOrWhiteSpace(type))
        {
            throw new ArgumentException("The mount type must not be null, empty or whitespace.", nameof(type));
        }

        Source = source;
        Destination = destination;
        Type = type;
        IsReadOnly = isReadOnly;
    }

    /// <summary>
    /// Gets the mount source.
    /// </summary>
    public string Source { get; }

    /// <summary>
    /// Gets the destination inside the container.
    /// </summary>
    public string Destination { get; }

    /// <summary>
    /// Gets the mount type.
    /// </summary>
    public string Type { get; }

    /// <summary>
    /// Gets whether the mount is read-only.
    /// </summary>
    public bool IsReadOnly { get; }
}

/// <summary>
/// Health observed for a container.
/// </summary>
public sealed record ContainerHealth
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ContainerHealth"/> class.
    /// </summary>
    /// <param name="status">Current health state.</param>
    /// <param name="consecutiveFailures">Consecutive failed health checks.</param>
    /// <param name="lastCheckedAt">Most recent check time where available.</param>
    /// <param name="isConfigured">Whether a health check is configured.</param>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="consecutiveFailures"/> is negative.</exception>
    public ContainerHealth(HealthStatus status, int consecutiveFailures, DateTimeOffset? lastCheckedAt, bool isConfigured)
    {
        if (consecutiveFailures < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(consecutiveFailures), consecutiveFailures, "The failure count must not be negative.");
        }

        Status = status;
        ConsecutiveFailures = consecutiveFailures;
        LastCheckedAt = lastCheckedAt;
        IsConfigured = isConfigured;
    }

    /// <summary>
    /// Gets the current health state.
    /// </summary>
    public HealthStatus Status { get; }

    /// <summary>
    /// Gets the consecutive failed health checks.
    /// </summary>
    public int ConsecutiveFailures { get; }

    /// <summary>
    /// Gets the most recent check time where available.
    /// </summary>
    public DateTimeOffset? LastCheckedAt { get; }

    /// <summary>
    /// Gets whether a health check is configured.
    /// </summary>
    public bool IsConfigured { get; }
}
