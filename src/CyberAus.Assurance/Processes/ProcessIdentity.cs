namespace CyberAus.Assurance.Processes;

/// <summary>
/// The identity observed for a process.
/// </summary>
/// <remarks>
/// Null numeric and Boolean values mean the information was not observed;
/// they are never coerced into an affirmative verdict. An identity with all
/// values null and no groups denotes a process that could not be observed.
/// </remarks>
public sealed record ProcessIdentity
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ProcessIdentity"/> class.
    /// </summary>
    /// <param name="name">Observed account name.</param>
    /// <param name="userId">Effective numeric user ID when available.</param>
    /// <param name="groupId">Numeric group ID when available.</param>
    /// <param name="groups">Observed group memberships.</param>
    /// <param name="isElevated">Elevated, unprivileged or unknown.</param>
    /// <exception cref="ArgumentNullException"><paramref name="groups"/> is null.</exception>
    public ProcessIdentity(string? name, uint? userId, uint? groupId, IReadOnlyList<string> groups, bool? isElevated)
    {
        ArgumentNullException.ThrowIfNull(groups);
        Name = name;
        UserId = userId;
        GroupId = groupId;
        Groups = groups.ToArray();
        IsElevated = isElevated;
    }

    /// <summary>
    /// Gets the observed account name.
    /// </summary>
    public string? Name { get; }

    /// <summary>
    /// Gets the effective numeric user ID when available.
    /// </summary>
    public uint? UserId { get; }

    /// <summary>
    /// Gets the numeric group ID when available.
    /// </summary>
    public uint? GroupId { get; }

    /// <summary>
    /// Gets the observed group memberships.
    /// </summary>
    public IReadOnlyList<string> Groups { get; }

    /// <summary>
    /// Gets whether the process is elevated, unprivileged or unknown.
    /// </summary>
    public bool? IsElevated { get; }

    /// <summary>
    /// Determines whether another identity has the same observed values.
    /// </summary>
    /// <param name="other">Identity to compare.</param>
    /// <returns><see langword="true"/> when all values, including group sequences, are equal.</returns>
    public bool Equals(ProcessIdentity? other)
        => other is not null
           && Name == other.Name
           && UserId == other.UserId
           && GroupId == other.GroupId
           && IsElevated == other.IsElevated
           && Groups.SequenceEqual(other.Groups);

    /// <summary>
    /// Returns a hash code consistent with value equality.
    /// </summary>
    /// <returns>A hash code for this identity.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Name);
        hash.Add(UserId);
        hash.Add(GroupId);
        hash.Add(IsElevated);
        foreach (string group in Groups)
        {
            hash.Add(group);
        }

        return hash.ToHashCode();
    }
}
