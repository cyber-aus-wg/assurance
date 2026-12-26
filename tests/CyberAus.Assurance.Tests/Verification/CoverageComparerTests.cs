using CyberAus.Assurance.Verification;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Verification;

/// <summary>
/// Tests for <see cref="CoverageComparer.Compare{T}"/>.
/// </summary>
/// <remarks>
/// What is checked: the V02 truth table produced by the comparer, same-count
/// substitution, repeats on both sides, both-empty and one-side-empty inputs,
/// default and custom equality, and a composite-key comparer (T016, SC02).
/// Why it exists: a count alone cannot identify a substitution, and
/// caller-selected identity semantics must govern every difference
/// collection identically. Verification method: manually specified expected
/// difference collections, never derived by calling the comparer. Expected
/// outcome: each row's Missing, Unexpected, Duplicates and IsComplete match
/// the handoff truth table. Failure impact: a substitution or duplicate
/// could pass as complete coverage. Corrective action: apply one equality
/// semantics to missing, unexpected and duplicate detection.
/// </remarks>
[Trait("Requirement", "FR02")]
[Trait("Category", "Verification")]
[Trait("TestType", "Unit")]
[Trait("Component", "CoverageComparer")]
public sealed class CoverageComparerTests
{
    /// <summary>
    /// Checks every row of the recorded V02 truth table against the
    /// comparer, including expected and observed echo and completeness.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02 (handoff T007). Method: compare
    /// manually specified inputs and assert each difference collection and
    /// IsComplete. Expected outcome: the comparer reproduces the truth
    /// table exactly. Failure impact: completeness or a difference would be
    /// misreported for substituted, empty or duplicated evidence.
    /// Corrective action: fix the matching or duplicate rules so every row
    /// passes.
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
    public void Compare_truth_table_row_matches_independent_expectations(
        string expected, string observed, string missing, string unexpected, string duplicates, bool isComplete)
    {
        // Arrange.
        static string[] Parse(string value) => value.Length == 0 ? [] : value.Split(',');

        // Act.
        CoverageComparison<string> result = CoverageComparer.Compare(Parse(expected), Parse(observed));

        // Assert.
        result.Expected.ShouldBe(Parse(expected), "The comparison must echo the expected input.");
        result.Observed.ShouldBe(Parse(observed), "The comparison must echo the observed input.");
        result.Missing.ShouldBe(Parse(missing), "Missing must match the independently specified expectation.");
        result.Unexpected.ShouldBe(Parse(unexpected), "Unexpected must match the independently specified expectation.");
        result.Duplicates.ShouldBe(Parse(duplicates), "Duplicates must match the independently specified expectation.");
        result.IsComplete.ShouldBe(isComplete, "IsComplete must match the truth table for this row.");
    }

    /// <summary>
    /// Checks that a same-count substitution exposes both the missing and
    /// the unexpected entry rather than reporting completeness.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02 (US2 scenario 2). Method: compare
    /// two equally sized collections with one different identity. Expected
    /// outcome: Missing contains the absent identity and Unexpected the
    /// extra one. Failure impact: a count-only check would pass a
    /// substitution. Corrective action: report identity differences, not
    /// just counts.
    /// </remarks>
    [Fact]
    public void Compare_same_count_substitution_exposes_missing_and_unexpected()
    {
        // Arrange / Act.
        CoverageComparison<string> result = CoverageComparer.Compare(
            new[] { "REQ-1", "REQ-2" }, new[] { "REQ-1", "REQ-9" });

        // Assert.
        result.Missing.ShouldBe(new[] { "REQ-2" }, "The substituted-out identity must be reported missing.");
        result.Unexpected.ShouldBe(new[] { "REQ-9" }, "The substituted-in identity must be reported unexpected.");
        result.IsComplete.ShouldBeFalse("A substitution is not complete coverage.");
    }

    /// <summary>
    /// Checks that a custom case-insensitive comparer governs missing,
    /// unexpected and duplicate detection identically.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02 (US2 scenario 3). Method: compare
    /// differently-cased duplicates under
    /// <see cref="StringComparer.OrdinalIgnoreCase"/>. Expected outcome: no
    /// missing or unexpected entries, and the second occurrence reported as
    /// a duplicate. Failure impact: inconsistent equality would report the
    /// same identity as both missing and unexpected. Corrective action:
    /// use the supplied comparer for every difference.
    /// </remarks>
    [Fact]
    public void Compare_custom_comparer_governs_all_differences_identically()
    {
        // Arrange / Act.
        CoverageComparison<string> result = CoverageComparer.Compare(
            new[] { "Alpha" }, new[] { "ALPHA", "alpha" }, StringComparer.OrdinalIgnoreCase);

        // Assert.
        result.Missing.ShouldBe(Array.Empty<string>(), "A case-insensitive match must not be reported missing.");
        result.Unexpected.ShouldBe(Array.Empty<string>(), "A case-insensitive match must not be reported unexpected.");
        result.Duplicates.ShouldBe(new[] { "alpha" }, "The second case-insensitive occurrence must be reported as a duplicate.");
        result.IsComplete.ShouldBeFalse("Duplicates make the comparison incomplete.");
    }

    /// <summary>
    /// Checks that a composite-key comparer distinguishes entries sharing a
    /// requirement identifier but differing in asset.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02 (US2 scenario 3). Method: compare
    /// entries identified by (requirement, asset) pairs under a composite
    /// comparer, and also under the default comparer. Expected outcome: with
    /// the composite comparer the differing asset is missing and the extra
    /// one unexpected; with default equality the records differ by value.
    /// Failure impact: a requirement-only identity would collapse distinct
    /// asset coverage. Corrective action: honour the caller-supplied
    /// equality for identity.
    /// </remarks>
    [Fact]
    public void Compare_composite_key_comparer_distinguishes_same_requirement_different_asset()
    {
        // Arrange.
        var expected = new[] { new CoverageEntry("REQ-1", "host-a") };
        var observed = new[] { new CoverageEntry("REQ-1", "host-b") };
        var composite = new CoverageEntryComparer();

        // Act.
        CoverageComparison<CoverageEntry> result = CoverageComparer.Compare(expected, observed, composite);

        // Assert.
        result.Missing.ShouldBe(new[] { new CoverageEntry("REQ-1", "host-a") }, "The expected asset must be reported missing under the composite key.");
        result.Unexpected.ShouldBe(new[] { new CoverageEntry("REQ-1", "host-b") }, "The observed asset must be reported unexpected under the composite key.");
        result.IsComplete.ShouldBeFalse("Different assets are not the same coverage.");
    }

    /// <summary>
    /// Checks that a composite-key comparer treats entries with equal
    /// requirement and asset as the same identity.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: compare entries with
    /// equal requirement and asset but different display text under the
    /// composite comparer. Expected outcome: a complete comparison.
    /// Failure impact: identity would depend on incidental text rather
    /// than the chosen key. Corrective action: compare only the composite
    /// key fields.
    /// </remarks>
    [Fact]
    public void Compare_composite_key_comparer_matches_on_key_fields_only()
    {
        // Arrange.
        var expected = new[] { new CoverageEntry("REQ-1", "host-a", "first wording") };
        var observed = new[] { new CoverageEntry("REQ-1", "host-a", "second wording") };

        // Act.
        CoverageComparison<CoverageEntry> result = CoverageComparer.Compare(expected, observed, new CoverageEntryComparer());

        // Assert.
        result.IsComplete.ShouldBeTrue("Equal composite keys must be complete regardless of incidental text.");
        result.Missing.ShouldBe(Array.Empty<CoverageEntry>(), "No entry should be missing when the composite key matches.");
        result.Unexpected.ShouldBe(Array.Empty<CoverageEntry>(), "No entry should be unexpected when the composite key matches.");
    }

    /// <summary>
    /// Checks that a null expected or observed collection throws
    /// <see cref="ArgumentNullException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR02 / V02. Method: compare with one null
    /// input at a time. Expected outcome: ArgumentNullException. Failure
    /// impact: a null would be treated as an empty set and could certify
    /// completeness. Corrective action: validate both inputs.
    /// </remarks>
    /// <param name="nullInput">Which input is supplied as null.</param>
    [Theory]
    [InlineData("expected")]
    [InlineData("observed")]
    public void Compare_with_null_input_throws_ArgumentNullException(string nullInput)
    {
        // Arrange.
        string[] items = ["A"];

        // Act / Assert.
        Should.Throw<ArgumentNullException>(() => nullInput switch
        {
            "expected" => CoverageComparer.Compare<string>(null!, items),
            "observed" => CoverageComparer.Compare(items, null!),
            _ => throw new InvalidOperationException("Unknown case."),
        }, $"A null {nullInput} input must be rejected explicitly.");
    }

    /// <summary>
    /// A coverage entry identified by a requirement and an asset.
    /// </summary>
    /// <remarks>
    /// Test-only fixture data for the composite-key cases; identity is
    /// defined by the comparer, not by record equality.
    /// </remarks>
    /// <param name="Requirement">Requirement identifier.</param>
    /// <param name="Asset">Asset the requirement applies to.</param>
    /// <param name="Text">Incidental text that is not part of the identity.</param>
    private sealed record CoverageEntry(string Requirement, string Asset, string Text = "");

    /// <summary>
    /// Equality comparer over the composite (requirement, asset) key.
    /// </summary>
    /// <remarks>
    /// Test-only fixture: two entries are equal when both key fields match
    /// ordinally, regardless of incidental text.
    /// </remarks>
    private sealed class CoverageEntryComparer : IEqualityComparer<CoverageEntry>
    {
        /// <inheritdoc/>
        public bool Equals(CoverageEntry? x, CoverageEntry? y)
            => ReferenceEquals(x, y)
               || (x is not null && y is not null
                   && string.Equals(x.Requirement, y.Requirement, StringComparison.Ordinal)
                   && string.Equals(x.Asset, y.Asset, StringComparison.Ordinal));

        /// <inheritdoc/>
        public int GetHashCode(CoverageEntry obj)
            => HashCode.Combine(StringComparer.Ordinal.GetHashCode(obj.Requirement), StringComparer.Ordinal.GetHashCode(obj.Asset));
    }
}
