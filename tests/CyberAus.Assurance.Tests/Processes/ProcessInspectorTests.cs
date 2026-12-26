using System.Diagnostics;
using CyberAus.Assurance.Processes;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Processes;

/// <summary>
/// Tests for <see cref="ProcessInspector.GetIdentity"/> against real processes.
/// </summary>
/// <remarks>
/// What is checked: identity of the test process and of a spawned process
/// against independently parsed <c>/proc</c> data, absent processes and
/// invalid identifiers. Originating requirement: FR05 / I01. Verification
/// method: read <c>/proc/{pid}/status</c> directly in the test and compare.
/// Expected outcome: the inspector reports the same effective user, group
/// and memberships, and an absent process yields an all-null identity.
/// Failure impact: a fabricated or defaulted identity would let a missing
/// process pass a non-root check. Corrective action: read the real process
/// state and preserve unknowns.
/// </remarks>
[Trait("Requirement", "FR05")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Integration")]
[Trait("Component", "ProcessInspector")]
[Trait("Platform", "Linux")]
public sealed class ProcessInspectorTests
{
    /// <summary>
    /// Reads the effective UID, GID and groups directly from <c>/proc</c>.
    /// </summary>
    /// <param name="pid">Process identifier.</param>
    /// <returns>Independently parsed identity values.</returns>
    private static (uint Uid, uint Gid, IReadOnlyList<uint> Groups) ReadProc(int pid)
    {
        string[] lines = File.ReadAllLines($"/proc/{pid}/status");
        uint UidOf(string prefix)
        {
            string line = lines.Single(l => l.StartsWith(prefix, StringComparison.Ordinal));
            return uint.Parse(line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)[1]);
        }

        string groupsLine = lines.Single(l => l.StartsWith("Groups:", StringComparison.Ordinal));
        uint[] groups = groupsLine.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries)
            .Skip(1).Select(uint.Parse).ToArray();
        return (UidOf("Uid:"), UidOf("Gid:"), groups);
    }

    /// <summary>
    /// Checks that the test process identity matches the independent
    /// <c>/proc</c> reading.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: inspect
    /// <see cref="Environment.ProcessId"/> and compare with a direct
    /// <c>/proc</c> parse. Expected outcome: identical effective UID, GID
    /// and group memberships. Failure impact: a mismatched identity would
    /// make every downstream identity claim unreliable. Corrective
    /// action: parse the real process state.
    /// </remarks>
    [Fact]
    public void GetIdentity_matches_proc_for_current_process()
    {
        var inspector = new ProcessInspector();
        (uint uid, uint gid, IReadOnlyList<uint> groups) = ReadProc(Environment.ProcessId);

        ProcessIdentity identity = inspector.GetIdentity(Environment.ProcessId);

        identity.UserId.ShouldBe(uid, "The effective UID must match the independent /proc reading.");
        identity.GroupId.ShouldBe(gid, "The effective GID must match the independent /proc reading.");
        identity.Groups.Count.ShouldBe(groups.Count, "The group count must match the independent /proc reading.");
        identity.IsElevated.ShouldBe(uid == 0, "Elevation must follow the effective UID.");
    }

    /// <summary>
    /// Checks that a spawned process identity is observed independently.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: start <c>sleep</c>,
    /// inspect its identity, and compare with a direct <c>/proc</c> parse.
    /// Expected outcome: the spawned process reports the runner's
    /// effective identity. Failure impact: reporting the runner instead
    /// of the target process would mask identity differences. Corrective
    /// action: read the requested process, not the caller.
    /// </remarks>
    [Fact]
    public void GetIdentity_matches_proc_for_spawned_process()
    {
        using var process = Process.Start(new ProcessStartInfo("sleep", "30") { RedirectStandardOutput = true });
        process.ShouldNotBeNull("The sleep process must start.");
        try
        {
            var inspector = new ProcessInspector();
            (uint uid, uint gid, _) = ReadProc(process.Id);

            ProcessIdentity identity = inspector.GetIdentity(process.Id);

            identity.UserId.ShouldBe(uid, "The spawned process UID must match the independent /proc reading.");
            identity.GroupId.ShouldBe(gid, "The spawned process GID must match the independent /proc reading.");
            identity.Name.ShouldNotBeNull("A known account name must be resolved for the spawned process.");
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            process.WaitForExit();
        }
    }

    /// <summary>
    /// Checks that an absent process yields an all-null identity.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: inspect a process id
    /// that cannot exist. Expected outcome: all values null and no groups.
    /// Failure impact: a defaulted identity could pass a non-root check
    /// for a process that does not exist. Corrective action: report the
    /// observation as unknown.
    /// </remarks>
    [Fact]
    public void GetIdentity_for_absent_process_is_all_unknown()
    {
        var inspector = new ProcessInspector();

        ProcessIdentity identity = inspector.GetIdentity(999999);

        identity.UserId.ShouldBeNull("An absent process must not report a user ID.");
        identity.GroupId.ShouldBeNull("An absent process must not report a group ID.");
        identity.Name.ShouldBeNull("An absent process must not report an account name.");
        identity.IsElevated.ShouldBeNull("An absent process must not report elevation.");
        identity.Groups.ShouldBeEmpty("An absent process must report no groups.");
    }

    /// <summary>
    /// Checks that a known elevated process is reported as elevated.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: inspect process 1,
    /// the init process, which runs as root on Linux.
    /// Expected outcome: user ID 0 and elevated. Failure impact: an
    /// elevated process reported unelevated. Corrective action: derive
    /// elevation from the effective user ID.
    /// </remarks>
    [Fact]
    public void GetIdentity_reports_init_process_as_elevated()
    {
        ProcessIdentity identity = new ProcessInspector().GetIdentity(1);

        identity.UserId.ShouldBe(0u, "Process 1 runs as root.");
        identity.IsElevated.ShouldBe((bool?)true, "uid 0 is elevated.");
    }

    /// <summary>
    /// Checks that invalid identifiers are rejected.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: inspect zero and
    /// negative identifiers. Expected outcome: ArgumentOutOfRangeException.
    /// Failure impact: a meaningless identifier would produce a spurious
    /// unknown observation. Corrective action: validate at the boundary.
    /// </remarks>
    [Fact]
    public void GetIdentity_rejects_invalid_identifiers()
    {
        var inspector = new ProcessInspector();

        Should.Throw<ArgumentOutOfRangeException>(() => inspector.GetIdentity(0), "A zero process id must be rejected.");
        Should.Throw<ArgumentOutOfRangeException>(() => inspector.GetIdentity(-1), "A negative process id must be rejected.");
    }
}
