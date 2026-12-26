using CyberAus.Assurance.Processes;

namespace CyberAus.Assurance.Files;

/// <summary>
/// Permission attributes observed for a path.
/// </summary>
public sealed record FilePermissions
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FilePermissions"/> class.
    /// </summary>
    /// <param name="path">Inspected path.</param>
    /// <param name="unixMode">Unix permission bits where applicable.</param>
    /// <param name="isReadOnly">Read-only attribute of the inspected object.</param>
    /// <param name="isSymbolicLink">Whether the path is a symbolic link.</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or whitespace.</exception>
    public FilePermissions(string path, UnixFileMode? unixMode, bool isReadOnly, bool isSymbolicLink)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("The path must not be null, empty or whitespace.", nameof(path));
        }

        Path = path;
        UnixMode = unixMode;
        IsReadOnly = isReadOnly;
        IsSymbolicLink = isSymbolicLink;
    }

    /// <summary>
    /// Gets the inspected path.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the Unix permission bits where applicable.
    /// </summary>
    public UnixFileMode? UnixMode { get; }

    /// <summary>
    /// Gets the read-only attribute of the inspected object.
    /// </summary>
    public bool IsReadOnly { get; }

    /// <summary>
    /// Gets whether the path is a symbolic link.
    /// </summary>
    public bool IsSymbolicLink { get; }
}

/// <summary>
/// Ownership observed for a path.
/// </summary>
public sealed record FileOwnership
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileOwnership"/> class.
    /// </summary>
    /// <param name="owner">Owner name.</param>
    /// <param name="group">Group name where available.</param>
    /// <param name="userId">Numeric owner identifier where available.</param>
    /// <param name="groupId">Numeric group identifier where available.</param>
    /// <exception cref="ArgumentException"><paramref name="owner"/> is null, empty or whitespace.</exception>
    public FileOwnership(string owner, string? group, uint? userId, uint? groupId)
    {
        if (string.IsNullOrWhiteSpace(owner))
        {
            throw new ArgumentException("The owner must not be null, empty or whitespace.", nameof(owner));
        }

        Owner = owner;
        Group = group;
        UserId = userId;
        GroupId = groupId;
    }

    /// <summary>
    /// Gets the owner name.
    /// </summary>
    public string Owner { get; }

    /// <summary>
    /// Gets the group name where available.
    /// </summary>
    public string? Group { get; }

    /// <summary>
    /// Gets the numeric owner identifier where available.
    /// </summary>
    public uint? UserId { get; }

    /// <summary>
    /// Gets the numeric group identifier where available.
    /// </summary>
    public uint? GroupId { get; }
}

/// <summary>
/// Effective access observed for a path under an identity.
/// </summary>
public sealed record FileAccessObservation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="FileAccessObservation"/> class.
    /// </summary>
    /// <param name="path">Path whose effective access was checked.</param>
    /// <param name="identity">Identity under which access was established.</param>
    /// <param name="canRead">Read access allowed, denied or unknown.</param>
    /// <param name="canWrite">Write access allowed, denied or unknown.</param>
    /// <param name="canExecute">Execute access allowed, denied or unknown.</param>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or whitespace.</exception>
    /// <exception cref="ArgumentNullException"><paramref name="identity"/> is null.</exception>
    public FileAccessObservation(string path, ProcessIdentity identity, bool? canRead, bool? canWrite, bool? canExecute)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("The path must not be null, empty or whitespace.", nameof(path));
        }

        ArgumentNullException.ThrowIfNull(identity);
        Path = path;
        Identity = identity;
        CanRead = canRead;
        CanWrite = canWrite;
        CanExecute = canExecute;
    }

    /// <summary>
    /// Gets the path whose effective access was checked.
    /// </summary>
    public string Path { get; }

    /// <summary>
    /// Gets the identity under which access was established.
    /// </summary>
    public ProcessIdentity Identity { get; }

    /// <summary>
    /// Gets read access: allowed, denied or unknown.
    /// </summary>
    public bool? CanRead { get; }

    /// <summary>
    /// Gets write access: allowed, denied or unknown.
    /// </summary>
    public bool? CanWrite { get; }

    /// <summary>
    /// Gets execute access: allowed, denied or unknown.
    /// </summary>
    public bool? CanExecute { get; }
}
