using CyberAus.Assurance.Processes;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Processes;

/// <summary>
/// Data tests for <see cref="ProcessIdentity"/>.
/// </summary>
/// <remarks>
/// What is checked: construction, validation, defensive copying, value
/// equality and preservation of unknown numeric and Boolean values.
/// Originating requirement: FR05 / I01. Verification method: construct
/// directly and inspect. Expected outcome: unknown values stay null and
/// never masquerade as a non-root or non-elevated verdict. Failure impact:
/// a coerced unknown would let a missing identity pass a non-root check.
/// Corrective action: keep numeric and Boolean fields nullable and copy
/// memberships at construction.
/// </remarks>
[Trait("Requirement", "FR05")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Unit")]
[Trait("Component", "ProcessIdentity")]
[Trait("Platform", "Linux")]
public sealed class ProcessIdentityTests
{
    /// <summary>
    /// Checks that unknown numeric and Boolean values remain null and are
    /// distinguishable from an observed unprivileged identity.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: construct an identity
    /// with no observed values and one with observed values. Expected
    /// outcome: the unknown identity keeps null UserId, GroupId and
    /// IsElevated, while the observed identity carries concrete values.
    /// Failure impact: coercing null to 0 or false would fabricate a
    /// non-root verdict. Corrective action: preserve nullability.
    /// </remarks>
    [Fact]
    public void Unknown_values_remain_null_and_distinct_from_observed()
    {
        var unknown = new ProcessIdentity(null, null, null, [], null);
        unknown.UserId.ShouldBeNull("An unobserved user ID must stay unknown, not zero.");
        unknown.GroupId.ShouldBeNull("An unobserved group ID must stay unknown, not zero.");
        unknown.IsElevated.ShouldBeNull("An unobserved elevation must stay unknown, not false.");

        var observed = new ProcessIdentity("maryinvents", 1000, 1000, ["users"], false);
        observed.UserId.ShouldBe(1000u, "An observed user ID must be preserved.");
        observed.IsElevated.ShouldBe((bool?)false, "An observed unprivileged identity must report IsElevated false.");
    }

    /// <summary>
    /// Checks that group memberships are defensively copied.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: construct from a mutable
    /// list, mutate the source, and inspect the instance. Expected outcome:
    /// the instance is unchanged. Failure impact: later mutation would
    /// rewrite an observation after the fact. Corrective action: copy
    /// collections at construction.
    /// </remarks>
    [Fact]
    public void Groups_are_defensively_copied()
    {
        var source = new List<string> { "users" };
        var identity = new ProcessIdentity("maryinvents", 1000, 1000, source, false);
        source.Add("sudo");

        identity.Groups.ShouldBe(["users"], "Mutating the source list must not change the observation.");
    }

    /// <summary>
    /// Checks that a null groups collection is rejected.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: construct with a null
    /// groups collection. Expected outcome: ArgumentNullException.
    /// Failure impact: a null collection would defer a failure to a later
    /// consumer. Corrective action: validate at the boundary.
    /// </remarks>
    [Fact]
    public void Null_groups_are_rejected()
    {
        Should.Throw<ArgumentNullException>(
            () => new ProcessIdentity("maryinvents", 1000, 1000, null!, false),
            "A null groups collection must be rejected at construction.");
    }

    /// <summary>
    /// Checks that identities with equal values compare equal.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR05 / I01. Method: construct two identities
    /// with the same values in distinct list instances. Expected outcome:
    /// they are equal. Failure impact: reference-based list comparison
    /// would make independent observations incomparable. Corrective
    /// action: compare membership sequences by value.
    /// </remarks>
    [Fact]
    public void Equal_values_compare_equal()
    {
        var first = new ProcessIdentity("maryinvents", 1000, 1000, ["users", "docker"], false);
        var second = new ProcessIdentity("maryinvents", 1000, 1000, new List<string> { "users", "docker" }, false);

        first.ShouldBe(second, "Identical observations must compare equal by value.");
        first.GetHashCode().ShouldBe(second.GetHashCode(), "Equal observations must share a hash code.");
    }
}
