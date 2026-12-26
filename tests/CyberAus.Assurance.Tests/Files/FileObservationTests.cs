using CyberAus.Assurance.Files;
using CyberAus.Assurance.Processes;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Files;

/// <summary>
/// Data tests for the file observation records.
/// </summary>
/// <remarks>
/// What is checked: construction, validation, unknown preservation and
/// equality of <see cref="FilePermissions"/>, <see cref="FileOwnership"/>
/// and <see cref="FileAccessObservation"/>. Originating requirement:
/// FR06 / I02. Verification method: construct directly and inspect.
/// Expected outcome: unknown mode, group and access values stay null and
/// are never mistaken for a confirmed denial. Failure impact: a coerced
/// unknown would report access as denied when it was never established.
/// Corrective action: preserve nullability and validate required values.
/// </remarks>
[Trait("Requirement", "FR06")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Unit")]
[Trait("Component", "FileInspector")]
[Trait("Platform", "Linux")]
public sealed class FileObservationTests
{
    /// <summary>
    /// Checks that unknown mode and group values remain null.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: construct observations
    /// with no mode, group or numeric identifiers. Expected outcome: the
    /// values stay null. Failure impact: a default mode or group would
    /// invent an attribute that was not observed. Corrective action:
    /// preserve nullability.
    /// </remarks>
    [Fact]
    public void Unknown_mode_and_group_values_remain_null()
    {
        var permissions = new FilePermissions("/tmp/unknown", null, false, false);
        permissions.UnixMode.ShouldBeNull("An unobserved Unix mode must stay unknown.");

        var ownership = new FileOwnership("maryinvents", null, null, null);
        ownership.Group.ShouldBeNull("An unobserved group name must stay unknown.");
        ownership.UserId.ShouldBeNull("An unobserved numeric owner ID must stay unknown.");
    }

    /// <summary>
    /// Checks that unknown access outcomes remain null, distinct from denial.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: construct an access
    /// observation with no established outcomes. Expected outcome: all
    /// three outcomes are null. Failure impact: a null coerced to false
    /// would present an inability to observe as a confirmed denial.
    /// Corrective action: keep access outcomes nullable.
    /// </remarks>
    [Fact]
    public void Unknown_access_outcomes_remain_null()
    {
        var identity = new ProcessIdentity(null, null, null, [], null);
        var observation = new FileAccessObservation("/tmp/unknown", identity, null, null, null);

        observation.CanRead.ShouldBeNull("Unestablished read access must stay unknown, not denied.");
        observation.CanWrite.ShouldBeNull("Unestablished write access must stay unknown, not denied.");
        observation.CanExecute.ShouldBeNull("Unestablished execute access must stay unknown, not denied.");
    }

    /// <summary>
    /// Checks that required values are validated at the boundary.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: construct with a null
    /// or empty path, owner or identity. Expected outcome: the appropriate
    /// argument exception. Failure impact: a meaningless observation would
    /// enter downstream comparisons. Corrective action: validate required
    /// values.
    /// </remarks>
    [Fact]
    public void Required_values_are_validated()
    {
        Should.Throw<ArgumentException>(
            () => new FilePermissions("", null, false, false),
            "An empty path must be rejected.");
        Should.Throw<ArgumentException>(
            () => new FileOwnership("", null, null, null),
            "An empty owner must be rejected.");
        Should.Throw<ArgumentNullException>(
            () => new FileAccessObservation("/tmp/x", null!, null, null, null),
            "A null identity must be rejected.");
    }

    /// <summary>
    /// Checks that equal observations compare equal.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR06 / I02. Method: construct two equal
    /// permission observations. Expected outcome: they compare equal.
    /// Failure impact: incomparable observations would defeat regression
    /// comparison. Corrective action: use value equality.
    /// </remarks>
    [Fact]
    public void Equal_permissions_compare_equal()
    {
        var first = new FilePermissions("/tmp/x", UnixFileMode.UserRead, false, false);
        var second = new FilePermissions("/tmp/x", UnixFileMode.UserRead, false, false);

        first.ShouldBe(second, "Identical permission observations must compare equal.");
    }
}
