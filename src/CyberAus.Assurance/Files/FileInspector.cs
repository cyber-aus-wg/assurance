using System.Runtime.InteropServices;
using CyberAus.Assurance.Processes;

namespace CyberAus.Assurance.Files;

/// <summary>
/// Inspects permissions, ownership and effective access to a specified path.
/// </summary>
/// <remarks>
/// Linux only. Metadata is read from the filesystem; effective access is
/// established by real operations under the current process identity (the
/// inspection context), never inferred from a single attribute. A missing
/// path fails explicitly with <see cref="FileNotFoundException"/>.
/// </remarks>
public sealed class FileInspector
{
    /// <summary>
    /// Inspects the permission attributes of the specified path.
    /// </summary>
    /// <param name="path">Path to inspect.</param>
    /// <returns>The observed permission attributes.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or whitespace.</exception>
    /// <exception cref="FileNotFoundException">The path does not exist.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform is not Linux.</exception>
    public FilePermissions GetPermissions(string path)
    {
        RequireLinux(path);
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            throw new FileNotFoundException("The inspected path does not exist.", path);
        }

        UnixFileMode mode = ModeOf(path);
        bool isReadOnly = (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0;
        bool isSymbolicLink = new FileInfo(path).LinkTarget is not null;
        return new FilePermissions(path, mode, isReadOnly, isSymbolicLink);
    }

    /// <summary>
    /// Inspects the ownership of the specified path.
    /// </summary>
    /// <param name="path">Path to inspect.</param>
    /// <returns>The observed ownership.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or whitespace.</exception>
    /// <exception cref="FileNotFoundException">The path does not exist.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform is not Linux.</exception>
    public FileOwnership GetOwnership(string path)
    {
        RequireLinux(path);
        StatResult stat = Stat(path);
        string? owner = LookupUserName(stat.Uid) ?? stat.Uid.ToString(System.Globalization.CultureInfo.InvariantCulture);
        string? group = LookupGroupName(stat.Gid);
        return new FileOwnership(owner, group, stat.Uid, stat.Gid);
    }

    /// <summary>
    /// Establishes effective access to the specified path under the current
    /// process identity.
    /// </summary>
    /// <param name="path">Path to check.</param>
    /// <returns>The access observation under the inspection identity.</returns>
    /// <exception cref="ArgumentException"><paramref name="path"/> is null, empty or whitespace.</exception>
    /// <exception cref="FileNotFoundException">The path does not exist.</exception>
    /// <exception cref="PlatformNotSupportedException">The platform is not Linux.</exception>
    public FileAccessObservation GetEffectiveAccess(string path)
    {
        RequireLinux(path);
        if (!File.Exists(path) && !Directory.Exists(path))
        {
            throw new FileNotFoundException("The inspected path does not exist.", path);
        }

        ProcessIdentity identity = new ProcessInspector().GetIdentity(Environment.ProcessId);
        bool? canRead = Directory.Exists(path) ? ProbeDirectoryRead(path) : ProbeFile(path, FileAccess.Read);
        bool? canWrite = Directory.Exists(path) ? ProbeDirectoryWrite(path) : ProbeFile(path, FileAccess.Write);
        bool? canExecute = EvaluateExecute(path, identity);
        return new FileAccessObservation(path, identity, canRead, canWrite, canExecute);
    }

    private static bool? ProbeFile(string path, FileAccess access)
    {
        try
        {
            using FileStream stream = File.Open(path, FileMode.Open, access);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static bool? ProbeDirectoryRead(string path)
    {
        try
        {
            Directory.GetFiles(path);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static bool? ProbeDirectoryWrite(string path)
    {
        string probe = Path.Combine(path, ".assurance-write-probe-" + Guid.NewGuid().ToString("N"));
        try
        {
            File.WriteAllText(probe, string.Empty);
            File.Delete(probe);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            return false;
        }
        catch (IOException)
        {
            return null;
        }
    }

    private static bool? EvaluateExecute(string path, ProcessIdentity identity)
    {
        if (identity.UserId is null || identity.GroupId is null)
        {
            return null;
        }

        StatResult stat = Stat(path);
        UnixFileMode mode = ModeOf(path);
        UnixFileMode bit = identity.UserId.Value == stat.Uid
            ? UnixFileMode.UserExecute
            : identity.GroupId.Value == stat.Gid || IsMemberOf(identity, stat.Gid)
                ? UnixFileMode.GroupExecute
                : UnixFileMode.OtherExecute;
        return (mode & bit) != 0;
    }

    private static bool IsMemberOf(ProcessIdentity identity, uint gid)
    {
        string? group = LookupGroupName(gid);
        return group is not null && identity.Groups.Contains(group);
    }

    private static UnixFileMode ModeOf(string path) =>
        OperatingSystem.IsWindows()
            ? throw new PlatformNotSupportedException("File inspection is supported on Linux only.")
            : File.GetUnixFileMode(path);

    private static StatResult Stat(string path)
    {
        byte[] buffer = new byte[256];
        if (statx(AtFdCwd, path, AtSymlinkNoFollow, StatxBasicStats, buffer) != 0)
        {
            throw new FileNotFoundException("The inspected path does not exist.", path);
        }

        return new StatResult(BitConverter.ToUInt32(buffer, 20), BitConverter.ToUInt32(buffer, 24));
    }

    private static void RequireLinux(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("The path must not be null, empty or whitespace.", nameof(path));
        }

        if (!OperatingSystem.IsLinux())
        {
            throw new PlatformNotSupportedException("File inspection is supported on Linux only.");
        }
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

    private readonly record struct StatResult(uint Uid, uint Gid);

    // struct statx is architecture-independent: stx_uid at offset 20 and
    // stx_gid at offset 24 (mask, blksize, attributes u64, nlink).
    private const int AtFdCwd = -100;
    private const int AtSymlinkNoFollow = 0x100;
    private const uint StatxBasicStats = 0x7ff;

    [DllImport("libc", EntryPoint = "statx", SetLastError = true, CharSet = CharSet.Ansi)]
    private static extern int statx(int dirfd, string path, int flags, uint mask, byte[] buffer);
}
