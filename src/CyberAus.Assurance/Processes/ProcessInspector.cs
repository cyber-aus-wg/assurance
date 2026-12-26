namespace CyberAus.Assurance.Processes;

/// <summary>
/// Establishes the identity of a specified running process.
/// </summary>
/// <remarks>
/// Linux only: identity is read from <c>/proc/{pid}/status</c> and account
/// names from <c>/etc/passwd</c> and <c>/etc/group</c>. An absent process
/// yields an all-null <see cref="ProcessIdentity"/> rather than a fabricated
/// identity. Other platforms throw <see cref="PlatformNotSupportedException"/>.
/// </remarks>
public sealed class ProcessInspector
{
    /// <summary>
    /// Establishes the identity of the specified process.
    /// </summary>
    /// <param name="processId">Process identifier to inspect.</param>
    /// <returns>The observed identity; all values null when the process cannot be observed.</returns>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="processId"/> is not positive.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform is not Linux.</exception>
    public ProcessIdentity GetIdentity(int processId)
    {
        if (processId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(processId), processId, "The process id must be positive.");
        }

        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("Process identity inspection is supported on Linux only.");
        }

        string statusPath = $"/proc/{processId}/status";
        if (!File.Exists(statusPath))
        {
            return new ProcessIdentity(null, null, null, [], null);
        }

        string[] lines = File.ReadAllLines(statusPath);
        uint? ParseField(string prefix, int index)
        {
            string? line = lines.FirstOrDefault(l => l.StartsWith(prefix, StringComparison.Ordinal));
            if (line is null)
            {
                return null;
            }

            string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            return parts.Length > index && uint.TryParse(parts[index], out uint value) ? value : null;
        }

        uint? userId = ParseField("Uid:", 1);
        uint? groupId = ParseField("Gid:", 1);
        string? groupsLine = lines.FirstOrDefault(l => l.StartsWith("Groups:", StringComparison.Ordinal));
        List<string> groups = [];
        if (groupsLine is not null)
        {
            foreach (string part in groupsLine.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries).Skip(1))
            {
                if (uint.TryParse(part, out uint gid))
                {
                    string? groupName = LookupGroupName(gid);
                    if (groupName is not null)
                    {
                        groups.Add(groupName);
                    }
                }
            }
        }

        string? name = userId is not null ? LookupUserName(userId.Value) : null;
        bool? isElevated = userId is null ? null : userId.Value == 0;
        return new ProcessIdentity(name, userId, groupId, groups, isElevated);
    }

    private static string? LookupUserName(uint uid)
    {
        if (!File.Exists("/etc/passwd"))
        {
            return null;
        }

        foreach (string line in File.ReadLines("/etc/passwd"))
        {
            string[] parts = line.Split(':');
            if (parts.Length >= 3 && uint.TryParse(parts[2], out uint value) && value == uid)
            {
                return parts[0];
            }
        }

        return null;
    }

    private static string? LookupGroupName(uint gid)
    {
        if (!File.Exists("/etc/group"))
        {
            return null;
        }

        foreach (string line in File.ReadLines("/etc/group"))
        {
            string[] parts = line.Split(':');
            if (parts.Length >= 3 && uint.TryParse(parts[2], out uint value) && value == gid)
            {
                return parts[0];
            }
        }

        return null;
    }
}
