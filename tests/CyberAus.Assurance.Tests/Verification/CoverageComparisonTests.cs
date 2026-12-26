using CyberAus.Assurance.Verification;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Verification;

/// <summary>
/// Tests for the <see cref="CoverageComparison{T}"/> report type.
/// </summary>
/// <remarks>
/// What is checked: construction from independently specified collections,
/// defensive copying, null validation, the recorded V02 completeness truth
/// table and immutability of the exposed collections (T009, T010, T014).
/// Why it exists: the comparison report is the evidence surface for coverage;
/// mutating source data after construction or accepting nulls would corrupt
/// that evidence. Verification method: construct with manually specified
/// inputs and expected property values, never by calling a production
/// comparer. Expected outcome: every property echoes the specified data and
/// <see cref="CoverageComparison{T}.IsComplete"/> matches the truth table.
/// Failure impact: a caller could mistake a mutated or defaulted report for
/// the comparison that was actually made. Corrective action: copy inputs
/// defensively and validate every argument.
/// </remarks>
[Trait("Requirement", "FR02")]
[Trait("Category", "Verification")]
[Trait("TestType", "Unit")]
[Trait("Component", "CoverageComparison")]
public sealed class CoverageComparisonTests
{
    /// <summary>
    /// Checks that construction exposes each independently specified
    /// collection and completeness flag in input order.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: construct with distinct
    /// manually specified collections and assert each property. Expected
    /// outcome: properties equal the specified data in order. Failure impact:
    /// a swapped or dropped collection would misstate the comparison.
    /// Corrective action: store each argument under its own property.
    /// </remarks>
    [Fact]
    public void Constructor_exposes_each_specified_collection_in_order()
    {
        // Arrange / Act.
        var comparison = new CoverageComparison<string>(
            expected: ["A", "B", "C"],
            observed: ["A", "X"],
            missing: ["B", "C"],
            unexpected: ["X"],
            duplicates: [],
            isComplete: false);

        // Assert.
        comparison.Expected.ShouldBe(new[] { "A", "B", "C" }, "Expected must echo the specified expected collection in order.");
        comparison.Observed.ShouldBe(new[] { "A", "X" }, "Observed must echo the specified observed collection in order.");
        comparison.Missing.ShouldBe(new[] { "B", "C" }, "Missing must echo the specified missing collection in order.");
        comparison.Unexpected.ShouldBe(new[] { "X" }, "Unexpected must echo the specified unexpected collection in order.");
        comparison.Duplicates.ShouldBe(Array.Empty<string>(), "Duplicates must echo the specified duplicates collection.");
        comparison.IsComplete.ShouldBeFalse("IsComplete must echo the specified completeness flag.");
    }

    /// <summary>
    /// Checks that later mutation of a source collection cannot change a
    /// constructed comparison.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: construct from mutable
    /// lists, then mutate every source list and re-inspect the properties.
    /// Expected outcome: all properties retain the original data. Failure
    /// impact: evidence would change after the fact. Corrective action:
    /// defensively copy each argument at construction.
    /// </remarks>
    [Fact]
    public void Constructor_defensively_copies_source_collections()
    {
        // Arrange.
        var expected = new List<string> { "A" };
        var observed = new List<string> { "A" };
        var missing = new List<string>();
        var unexpected = new List<string>();
        var duplicates = new List<string>();

        // Act.
        var comparison = new CoverageComparison<string>(expected, observed, missing, unexpected, duplicates, isComplete: true);
        expected.Add("MUTATED");
        observed.Add("MUTATED");
        missing.Add("MUTATED");
        unexpected.Add("MUTATED");
        duplicates.Add("MUTATED");

        // Assert.
        comparison.Expected.ShouldBe(new[] { "A" }, "Mutating the expected source must not change the report.");
        comparison.Observed.ShouldBe(new[] { "A" }, "Mutating the observed source must not change the report.");
        comparison.Missing.ShouldBe(Array.Empty<string>(), "Mutating the missing source must not change the report.");
        comparison.Unexpected.ShouldBe(Array.Empty<string>(), "Mutating the unexpected source must not change the report.");
        comparison.Duplicates.ShouldBe(Array.Empty<string>(), "Mutating the duplicates source must not change the report.");
    }

    /// <summary>
    /// Checks that the exposed collections are read-only views rather than
    /// mutable lists.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: inspect the runtime type
    /// of each exposed collection. Expected outcome: none is a mutable
    /// <see cref="List{T}"/>. Failure impact: a caller could rewrite the
    /// report after construction. Corrective action: expose
    /// <see cref="IReadOnlyCollection{T}"/> backed by copies.
    /// </remarks>
    [Fact]
    public void Exposed_collections_are_not_mutable_lists()
    {
        // Arrange / Act.
        var comparison = new CoverageComparison<string>(["A"], ["A"], [], [], [], isComplete: true);

        // Assert.
        comparison.Expected.ShouldNotBeOfType<List<string>>("Expected must not expose a mutable list.");
        comparison.Observed.ShouldNotBeOfType<List<string>>("Observed must not expose a mutable list.");
        comparison.Missing.ShouldNotBeOfType<List<string>>("Missing must not expose a mutable list.");
        comparison.Unexpected.ShouldNotBeOfType<List<string>>("Unexpected must not expose a mutable list.");
        comparison.Duplicates.ShouldNotBeOfType<List<string>>("Duplicates must not expose a mutable list.");
    }

    /// <summary>
    /// Checks that a null argument for any of the five collections throws
    /// <see cref="ArgumentNullException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: construct with one null
    /// collection at a time. Expected outcome: ArgumentNullException naming
    /// the offending argument. Failure impact: a null would surface later as
    /// a confusing failure or a silently empty difference. Corrective action:
    /// validate every collection at the boundary.
    /// </remarks>
    /// <param name="nullArgument">Name of the collection supplied as null.</param>
    [Theory]
    [InlineData("expected")]
    [InlineData("observed")]
    [InlineData("missing")]
    [InlineData("unexpected")]
    [InlineData("duplicates")]
    public void Constructor_with_null_collection_throws_ArgumentNullException(string nullArgument)
    {
        // Arrange.
        IEnumerable<string> expected = ["A"];
        IEnumerable<string> observed = ["A"];
        IEnumerable<string> missing = [];
        IEnumerable<string> unexpected = [];
        IEnumerable<string> duplicates = [];

        // Act / Assert.
        Should.Throw<ArgumentNullException>(() => nullArgument switch
        {
            "expected" => new CoverageComparison<string>(null!, observed, missing, unexpected, duplicates, true),
            "observed" => new CoverageComparison<string>(expected, null!, missing, unexpected, duplicates, true),
            "missing" => new CoverageComparison<string>(expected, observed, null!, unexpected, duplicates, true),
            "unexpected" => new CoverageComparison<string>(expected, observed, missing, null!, duplicates, true),
            "duplicates" => new CoverageComparison<string>(expected, observed, missing, unexpected, null!, true),
            _ => throw new InvalidOperationException("Unknown case."),
        }, $"A null {nullArgument} collection must be rejected explicitly.");
    }

    /// <summary>
    /// Checks the recorded V02 completeness truth table: each row is built
    /// from independently specified difference collections and the expected
    /// completeness flag.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02 (handoff T007 truth table).
    /// Method: construct a comparison per row and assert every difference
    /// collection and IsComplete. Expected outcome: the flags match the
    /// truth table, including both-empty complete-as-comparison and all
    /// duplicate rows incomplete. Failure impact: completeness would be
    /// misreported for substituted or duplicated evidence. Corrective
    /// action: keep IsComplete exactly as the emptiness of Missing,
    /// Unexpected and Duplicates in the comparer.
    /// </remarks>
    /// <param name="expected">Comma-separated expected items; empty string means none.</param>
    /// <param name="observed">Comma-separated observed items; empty string means none.</param>
    /// <param name="missing">Comma-separated expected missing items.</param>
    /// <param name="unexpected">Comma-separated expected unexpected items.</param>
    /// <param name="duplicates">Comma-separated expected duplicate items.</param>
    /// <param name="isComplete">Expected completeness flag for the row.</param>
    [Theory]
    [InlineData("A,B", "A,B", "", "", "", true)]
    [InlineData("A,B", "A,C", "B", "C", "", false)]
    [InlineData("A,B", "A", "B", "", "", false)]
    [InlineData("A", "A,B", "", "B", "", false)]
    [InlineData("", "", "", "", "", true)]
    [InlineData("A,B", "", "A,B", "", "", false)]
    [InlineData("", "A", "", "A", "", false)]
    [InlineData("A,A", "A", "", "", "A", false)]
    [InlineData("A", "A,A", "", "", "A", false)]
    [InlineData("A,B", "A,A,B", "", "", "A", false)]
    [InlineData("A,A", "A,A", "", "", "A,A", false)]
    public void Truth_table_row_matches_specified_differences_and_completeness(
        string expected, string observed, string missing, string unexpected, string duplicates, bool isComplete)
    {
        // Arrange.
        static string[] Parse(string value) => value.Length == 0 ? [] : value.Split(',');

        // Act.
        var comparison = new CoverageComparison<string>(
            Parse(expected), Parse(observed), Parse(missing), Parse(unexpected), Parse(duplicates), isComplete);

        // Assert.
        comparison.Expected.ShouldBe(Parse(expected), "The row's expected collection must be preserved.");
        comparison.Observed.ShouldBe(Parse(observed), "The row's observed collection must be preserved.");
        comparison.Missing.ShouldBe(Parse(missing), "The row's missing collection must match the truth table.");
        comparison.Unexpected.ShouldBe(Parse(unexpected), "The row's unexpected collection must match the truth table.");
        comparison.Duplicates.ShouldBe(Parse(duplicates), "The row's duplicates collection must match the truth table.");
        comparison.IsComplete.ShouldBe(isComplete, "The row's completeness must match the truth table.");
    }
}
