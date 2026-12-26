using CyberAus.Assurance.Containers;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Containers;

/// <summary>
/// Data tests for the container observation records.
/// </summary>
/// <remarks>
/// What is checked: construction, validation, defensive copying, equality
/// and the distinctness of unconfigured, unknown and observed states.
/// Originating requirement: FR08 / I04–I08. Verification method: construct
/// directly and inspect. Expected outcome: an unconfigured health check
/// stays distinguishable from an unknown one, and configured versus
/// effective identities are never merged. Failure impact: conflated
/// states would hide a stopped or unmonitored container. Corrective
/// action: keep the states explicit and copy collections.
/// </remarks>
[Trait("Requirement", "FR08")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Unit")]
[Trait("Component", "ContainerInspector")]
[Trait("Platform", "Linux")]
public sealed class ContainerObservationTests
{
    /// <summary>
    /// Checks that unconfigured and unknown health stay distinct.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR08 / I07. Method: construct health
    /// observations for an unconfigured check and an unrecognised state.
    /// Expected outcome: Status None with IsConfigured false, and Unknown
    /// with IsConfigured true. Failure impact: treating unconfigured as
    /// healthy would hide a missing probe. Corrective action: keep
    /// configuration and status separate.
    /// </remarks>
    [Fact]
    public void Unconfigured_and_unknown_health_stay_distinct()
    {
        var unconfigured = new ContainerHealth(HealthStatus.None, 0, null, false);
        unconfigured.Status.ShouldBe(HealthStatus.None, "An unconfigured check must report None.");
        unconfigured.IsConfigured.ShouldBeFalse("An unconfigured check must report IsConfigured false.");

        var unknown = new ContainerHealth(HealthStatus.Unknown, 0, null, true);
        unknown.Status.ShouldBe(HealthStatus.Unknown, "An unrecognised state must report Unknown.");
        unknown.IsConfigured.ShouldBeTrue("A configured check with an unknown state is still configured.");
    }

    /// <summary>
    /// Checks that a stopped container keeps a null start time.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR08 / I04. Method: construct information
    /// for a created container that never started. Expected outcome:
    /// StartedAt is null. Failure impact: a fabricated start time would
    /// claim a run that never happened. Corrective action: preserve
    /// nullability.
    /// </remarks>
    [Fact]
    public void Never_started_container_keeps_null_start()
    {
        var info = new ContainerInformation(
            "abc123", "fixture", "alpine:3.21", "sha256:abc", null,
            ContainerState.Created, DateTimeOffset.UnixEpoch, null, 0);

        info.StartedAt.ShouldBeNull("A container that never started must have no start time.");
        info.ConfiguredUser.ShouldBeNull("An absent configured user must stay null.");
    }

    /// <summary>
    /// Checks that security capability lists are defensively copied.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR08 / I05. Method: construct from a
    /// mutable list, mutate the source, and inspect the instance.
    /// Expected outcome: the instance is unchanged. Failure impact: later
    /// mutation would rewrite a security observation. Corrective action:
    /// copy collections at construction.
    /// </remarks>
    [Fact]
    public void Security_lists_are_defensively_copied()
    {
        var added = new List<string> { "NET_ADMIN" };
        var security = new ContainerSecurity(false, false, false, added, [], [], false, false);
        added.Add("SYS_ADMIN");

        security.AddedCapabilities.ShouldBe(["NET_ADMIN"], "Mutating the source list must not change the observation.");
    }

    /// <summary>
    /// Checks that required identifiers are validated.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR08 / I04, I08. Method: construct with an
    /// empty container id or mount destination. Expected outcome:
    /// ArgumentException. Failure impact: a meaningless observation would
    /// enter downstream comparisons. Corrective action: validate required
    /// values.
    /// </remarks>
    [Fact]
    public void Required_identifiers_are_validated()
    {
        Should.Throw<ArgumentException>(
            () => new ContainerInformation("", "x", "alpine", "sha256:x", null, ContainerState.Created, DateTimeOffset.UnixEpoch, null, 0),
            "An empty container id must be rejected.");
        Should.Throw<ArgumentException>(
            () => new ContainerMount("/host", "", "bind", false),
            "An empty mount destination must be rejected.");
    }

    /// <summary>
    /// Checks that equal security observations compare equal.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR08 / I05. Method: construct two equal
    /// security observations with distinct list instances. Expected
    /// outcome: they compare equal. Failure impact: reference-based list
    /// comparison would make independent observations incomparable.
    /// Corrective action: compare lists by value.
    /// </remarks>
    [Fact]
    public void Equal_security_observations_compare_equal()
    {
        var first = new ContainerSecurity(false, true, true, ["NET_ADMIN"], ["SYS_ADMIN"], ["no-new-privileges"], false, false);
        var second = new ContainerSecurity(false, true, true, new List<string> { "NET_ADMIN" }, new List<string> { "SYS_ADMIN" }, new List<string> { "no-new-privileges" }, false, false);

        first.ShouldBe(second, "Identical security observations must compare equal by value.");
    }
}
