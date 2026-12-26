using CyberAus.Assurance.Files;
using CyberAus.Assurance.Processes;
using System.Runtime.Versioning;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Files;

/// <summary>
/// Tests for <see cref="FileInspector"/> against a controlled file tree.
/// </summary>
/// <remarks>
/// What is checked: permission attributes, ownership and effective access
/// established by real operations under the inspection identity.
/// Originating requirement: FR06 / I02. Verification method: create files
/// with known modes and verify attributes independently with
/// <see cref="File.GetUnixFileMode"/>; attempt real reads and writes.
/// Expected outcome: metadata and effective access agree with the known
/// conditions, and missing paths fail explicitly. Failure impact: a
/// metadata-only access claim would misreport what an identity can do.
/// Corrective action: establish access by operating on the path.
/// </remarks>
[Trait("Requirement", "FR06")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Integration")]
[Trait("Component", "FileInspector")]
[Trait("Platform", "Linux")]
[SupportedOSPlatform("linux")]
public sealed class FileInspectorTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), "assurance-files-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// Creates the fixture tree and sets exact permission bits.
    /// </summary>
    /// <param name="name">File name inside the fixture root.</param>
    /// <param name="mode">Unix mode to apply.</param>
    /// <returns>The full path.</returns>
    private string FixtureFile(string name, UnixFileMode mode)
    {
        Directory.CreateDirectory(_root);
        string path = Path.Combine(_root, name);
        File.WriteAllText(path, "fixture");
        File.SetUnixFileMode(path, mode);
        return path;
    }

    /// <summary>
    /// Releases the fixture tree.
    /// </summary>
    public void Dispose()
    {
        if (Directory.Exists(_root))
        {
            Directory.Delete(_root, recursive: true);
        }
    }

    /// <summary>
    /// Checks that permission attributes match the independently set mode.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: set mode 0640, then
    /// inspect. Expected outcome: the reported mode equals the set mode
    /// and the path is not a symbolic link. Failure impact: a misreported
    /// mode would hide a real permission difference. Corrective action:
    /// read the mode from the filesystem.
    /// </remarks>
    [Fact]
    public void GetPermissions_reports_set_mode()
    {
        string path = FixtureFile("mode.txt", UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead);
        var inspector = new FileInspector();

        FilePermissions permissions = inspector.GetPermissions(path);

        permissions.Path.ShouldBe(path, "The inspected path must be echoed.");
        permissions.UnixMode.ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.GroupRead,
            "The reported mode must equal the mode set on the file.");
        permissions.IsSymbolicLink.ShouldBeFalse("A regular file is not a symbolic link.");
    }

    /// <summary>
    /// Checks that a symbolic link is reported as such.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: create a link to a
    /// fixture file and inspect the link. Expected outcome:
    /// IsSymbolicLink is true. Failure impact: following the link would
    /// attribute the target's properties to the link. Corrective action:
    /// report the link itself.
    /// </remarks>
    [Fact]
    public void GetPermissions_reports_symbolic_link()
    {
        string target = FixtureFile("target.txt", UnixFileMode.UserRead | UnixFileMode.UserWrite);
        string link = Path.Combine(_root, "link.txt");
        File.CreateSymbolicLink(link, target);
        var inspector = new FileInspector();

        inspector.GetPermissions(link).IsSymbolicLink.ShouldBeTrue("A symbolic link must be reported as a link.");
    }

    /// <summary>
    /// Checks that ownership reports the current account and numeric IDs.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: inspect a fixture file
    /// and compare with the test process identity. Expected outcome: the
    /// owner name and numeric IDs match the process identity. Failure
    /// impact: a wrong owner would misattribute the file. Corrective
    /// action: read ownership from the filesystem.
    /// </remarks>
    [Fact]
    public void GetOwnership_reports_current_account()
    {
        string path = FixtureFile("owned.txt", UnixFileMode.UserRead | UnixFileMode.UserWrite);
        var inspector = new FileInspector();
        ProcessIdentity identity = new ProcessInspector().GetIdentity(Environment.ProcessId);

        FileOwnership ownership = inspector.GetOwnership(path);

        ownership.Owner.ShouldBe(identity.Name, "The owner must be the account that created the file.");
        ownership.UserId.ShouldBe(identity.UserId, "The numeric owner ID must match the process identity.");
        ownership.GroupId.ShouldBe(identity.GroupId, "The numeric group ID must match the process identity.");
    }

    /// <summary>
    /// Checks that a missing path fails explicitly.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: inspect a path that
    /// does not exist. Expected outcome: FileNotFoundException. Failure
    /// impact: a defaulted observation would present a missing path as
    /// inspected. Corrective action: fail explicitly.
    /// </remarks>
    [Fact]
    public void Missing_path_fails_explicitly()
    {
        var inspector = new FileInspector();
        string missing = Path.Combine(_root, "absent.txt");

        Should.Throw<FileNotFoundException>(() => inspector.GetPermissions(missing), "A missing path must fail explicitly.");
        Should.Throw<FileNotFoundException>(() => inspector.GetOwnership(missing), "A missing path must fail explicitly.");
    }

    /// <summary>
    /// Checks that effective access follows real operations for a
    /// read-only file.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: set mode 0400 and
    /// inspect effective access. Expected outcome: CanRead true, CanWrite
    /// false, CanExecute false, and the identity is the test process.
    /// Failure impact: deriving access from a single attribute would
    /// report write access that does not exist. Corrective action:
    /// attempt the operations.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_follows_operations_for_read_only_file()
    {
        string path = FixtureFile("readonly.txt", UnixFileMode.UserRead);
        var inspector = new FileInspector();

        FileAccessObservation observation = inspector.GetEffectiveAccess(path);

        observation.CanRead.ShouldBe((bool?)true, "A 0400 file must be readable by its owner.");
        observation.CanWrite.ShouldBe((bool?)false, "A 0400 file must not be writable by its owner.");
        observation.CanExecute.ShouldBe((bool?)false, "A 0400 file must not be executable.");
        observation.Identity.UserId.ShouldBe(new ProcessInspector().GetIdentity(Environment.ProcessId).UserId,
            "The access identity must be the inspection context.");
    }

    /// <summary>
    /// Checks that a write-only file reports read denial and write success.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: set mode 0200 and
    /// inspect effective access. Expected outcome: CanRead false, CanWrite
    /// true. Failure impact: a metadata-only check could invert the
    /// result. Corrective action: attempt the operations.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_follows_operations_for_write_only_file()
    {
        string path = FixtureFile("writeonly.txt", UnixFileMode.UserWrite);
        var inspector = new FileInspector();

        FileAccessObservation observation = inspector.GetEffectiveAccess(path);

        observation.CanRead.ShouldBe((bool?)false, "A 0200 file must not be readable by its owner.");
        observation.CanWrite.ShouldBe((bool?)true, "A 0200 file must be writable by its owner.");
    }

    /// <summary>
    /// Checks that an executable file reports execute access.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: set mode 0755 and
    /// inspect effective access. Expected outcome: CanExecute true.
    /// Failure impact: a missing execute bit would let an executable be
    /// treated as data. Corrective action: evaluate the mode for the
    /// current identity class.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_reports_execute_for_executable()
    {
        string path = FixtureFile("run.sh", UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute | UnixFileMode.GroupRead | UnixFileMode.GroupExecute | UnixFileMode.OtherRead | UnixFileMode.OtherExecute);
        var inspector = new FileInspector();

        inspector.GetEffectiveAccess(path).CanExecute.ShouldBe((bool?)true, "A 0755 file must be executable by its owner.");
    }

    /// <summary>
    /// Checks that group or other permission does not grant the owner access.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: set mode 0044 on a file
    /// the test identity owns. Expected outcome: read and write denied even
    /// though metadata shows read bits. Failure impact: metadata would
    /// overstate access. Corrective action: attempt the operations.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_denies_owner_when_only_group_and_other_may_read()
    {
        string path = FixtureFile("groupother.txt", UnixFileMode.GroupRead | UnixFileMode.OtherRead);
        var inspector = new FileInspector();

        ((inspector.GetPermissions(path).UnixMode & UnixFileMode.OtherRead) != 0).ShouldBeTrue("Metadata shows a read bit.");
        FileAccessObservation observation = inspector.GetEffectiveAccess(path);

        observation.CanRead.ShouldBe((bool?)false, "The owner class is denied despite group and other read bits.");
        observation.CanWrite.ShouldBe((bool?)false, "No write bit is set.");
    }

    /// <summary>
    /// Checks directory read and write denial.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: a 0500 directory then a
    /// 0300 directory. Expected outcome: write denied then read denied.
    /// Failure impact: directory access misreported. Corrective action:
    /// probe by listing and creating.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_reports_directory_denials()
    {
        Directory.CreateDirectory(_root);
        string readOnly = Path.Combine(_root, "ro");
        string writeOnly = Path.Combine(_root, "wo");
        Directory.CreateDirectory(readOnly);
        Directory.CreateDirectory(writeOnly);
        File.SetUnixFileMode(readOnly, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        File.SetUnixFileMode(writeOnly, UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        var inspector = new FileInspector();
        try
        {
            FileAccessObservation ro = inspector.GetEffectiveAccess(readOnly);
            FileAccessObservation wo = inspector.GetEffectiveAccess(writeOnly);

            ro.CanRead.ShouldBe((bool?)true, "A 0500 directory is listable by its owner.");
            ro.CanWrite.ShouldBe((bool?)false, "A 0500 directory must refuse creation.");
            wo.CanRead.ShouldBe((bool?)false, "A 0300 directory must refuse listing.");
            wo.CanWrite.ShouldBe((bool?)true, "A 0300 directory accepts creation.");
        }
        finally
        {
            File.SetUnixFileMode(readOnly, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            File.SetUnixFileMode(writeOnly, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }

    /// <summary>
    /// Checks that an inaccessible parent yields denial or unknown, never access.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: a file inside a 0000
    /// directory. Expected outcome: read is not true. Failure impact:
    /// unreadable paths reported accessible. Corrective action: treat
    /// failed probes as denied or unknown.
    /// </remarks>
    [Fact]
    public void GetEffectiveAccess_in_inaccessible_directory_is_not_affirmative()
    {
        Directory.CreateDirectory(_root);
        string dir = Path.Combine(_root, "locked");
        Directory.CreateDirectory(dir);
        string file = Path.Combine(dir, "f.txt");
        File.WriteAllText(file, "x");
        File.SetUnixFileMode(dir, UnixFileMode.None);
        try
        {
            FileAccessObservation observation = new FileInspector().GetEffectiveAccess(file);

            observation.CanRead.ShouldNotBe((bool?)true, "A file in an untraversable directory must not be reported readable.");
        }
        catch (FileNotFoundException)
        {
            // Failing explicitly is also acceptable: the path cannot be observed.
        }
        finally
        {
            File.SetUnixFileMode(dir, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }
    }
}
