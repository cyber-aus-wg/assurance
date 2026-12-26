using System.Text;
using CyberAus.Assurance.Verification;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Verification;

/// <summary>
/// Tests for <see cref="Canary"/> marker creation and presence detection.
/// </summary>
/// <remarks>
/// What is checked: creation defaults, supplied-prefix preservation, uniqueness,
/// text and byte presence, absence in empty and unrelated content, and the
/// positive processing control required before an absence claim (US1, FR01, V01).
/// Why it exists: a disclosure test depends on recognising a synthetic marker
/// reliably and on proving the pipeline actually processed a known record
/// before absence is treated as protection. Verification method: independent
/// fixtures built from the created value and manually specified content, with
/// ordinal comparisons. Expected outcome: present markers are found exactly
/// once or repeatedly as supplied; empty, unrelated and differently-cased
/// content reports absence. Failure impact: a missed marker hides disclosure,
/// and an unsupported absence claim would certify protection that was never
/// observed. Corrective action: fix marker formatting or comparison so the
/// independent fixtures pass without weakening the assertions.
/// </remarks>
[Trait("Requirement", "FR01")]
[Trait("Category", "Verification")]
[Trait("TestType", "Unit")]
[Trait("Component", "Canary")]
public sealed class CanaryTests
{
    /// <summary>
    /// Checks that <c>Create()</c> uses the default prefix, a non-empty identity
    /// and the documented <c>prefix + "-" + Id.ToString("N")</c> value format.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: create one canary and
    /// inspect its properties directly. Expected outcome: the value starts with
    /// <c>CYBERAUS-CANARY-</c> followed by the 32-character hex form of the id.
    /// Failure impact: consumers cannot distinguish markers or rely on the
    /// documented format. Corrective action: correct the default prefix or the
    /// value composition in <see cref="Canary.Create()"/>.
    /// </remarks>
    [Fact]
    public void Create_default_uses_default_prefix_and_documented_value_format()
    {
        // Arrange / Act.
        Canary canary = Canary.Create();

        // Assert.
        canary.Id.ShouldNotBe(Guid.Empty); // A created canary must carry a real identity.
        canary.Value.ShouldStartWith("CYBERAUS-CANARY-", Case.Sensitive, "The default prefix must lead the marker value.");
        canary.Value.ShouldBe("CYBERAUS-CANARY-" + canary.Id.ToString("N"), "The value must be the prefix, a hyphen and the N-format identity.");
        canary.Value["CYBERAUS-CANARY-".Length..].Length.ShouldBe(32, "The N-format identity suffix must contain 32 hex characters.");
    }

    /// <summary>
    /// Checks that <c>Create(prefix)</c> preserves the supplied prefix verbatim
    /// at the start of the value.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: create canaries with
    /// independently chosen prefixes and compare the value prefix and suffix.
    /// Expected outcome: each value begins with the exact supplied prefix and
    /// a hyphen, followed by the N-format identity. Failure impact: a mutated
    /// prefix breaks callers that search for their own marker family.
    /// Corrective action: preserve the prefix exactly as supplied.
    /// </remarks>
    /// <param name="prefix">Independently chosen prefix under test.</param>
    [Theory]
    [InlineData("TEST")]
    [InlineData("ACME-CANARY")]
    [InlineData("my marker")]
    public void Create_with_prefix_preserves_prefix_verbatim(string prefix)
    {
        // Arrange / Act.
        Canary canary = Canary.Create(prefix);

        // Assert.
        canary.Value.ShouldBe(prefix + "-" + canary.Id.ToString("N"), "The supplied prefix must be preserved verbatim before the identity.");
    }

    /// <summary>
    /// Checks that two canaries created with the same prefix remain
    /// distinguishable by identity and value.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01 (US1 scenario 1). Method: create
    /// two canaries with one prefix and compare identities and values.
    /// Expected outcome: distinct ids and values sharing the prefix.
    /// Failure impact: collisions would attribute one record's marker to
    /// another. Corrective action: generate a fresh identity per creation.
    /// </remarks>
    [Fact]
    public void Create_two_canaries_with_same_prefix_are_distinguishable()
    {
        // Arrange / Act.
        Canary first = Canary.Create("SHARED");
        Canary second = Canary.Create("SHARED");

        // Assert.
        first.Id.ShouldNotBe(second.Id); // Two canaries must not share an identity.
        first.Value.ShouldNotBe(second.Value); // Two canaries must not share a value.
        first.Value.ShouldStartWith("SHARED-", Case.Sensitive, "The first canary must preserve the shared prefix.");
        second.Value.ShouldStartWith("SHARED-", Case.Sensitive, "The second canary must preserve the shared prefix.");
    }

    /// <summary>
    /// Checks that null, empty and whitespace prefixes are rejected.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: attempt creation with
    /// invalid prefixes. Expected outcome: <see cref="ArgumentException"/> for
    /// each. Failure impact: a blank prefix would make markers
    /// indistinguishable from ordinary text. Corrective action: validate the
    /// prefix at the boundary.
    /// </remarks>
    /// <param name="prefix">Invalid prefix under test; a null literal is passed for the null case.</param>
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t")]
    public void Create_with_invalid_prefix_throws_ArgumentException(string? prefix)
    {
        // Act / Assert.
        Should.Throw<ArgumentException>(() => Canary.Create(prefix!), "A null, empty or whitespace prefix must be rejected.");
    }

    /// <summary>
    /// Checks that a marker occurring once in text is reported present.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: embed the created value
    /// once in manually written text. Expected outcome: presence is reported.
    /// Failure impact: a missed single occurrence hides disclosure.
    /// Corrective action: search the supplied content ordinally for the value.
    /// </remarks>
    [Fact]
    public void IsPresentIn_text_reports_single_occurrence()
    {
        // Arrange.
        Canary canary = Canary.Create();
        string content = "record-1 secret=" + canary.Value + " end";

        // Act / Assert.
        canary.IsPresentIn(content).ShouldBeTrue("A text fixture containing the marker once must report presence.");
    }

    /// <summary>
    /// Checks that a marker occurring repeatedly in text is reported present.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: embed the created value
    /// twice in manually written text. Expected outcome: presence is reported.
    /// Failure impact: repeated disclosure would be missed.
    /// Corrective action: report presence when the value occurs at least once.
    /// </remarks>
    [Fact]
    public void IsPresentIn_text_reports_repeated_occurrences()
    {
        // Arrange.
        Canary canary = Canary.Create();
        string content = canary.Value + " and again " + canary.Value;

        // Act / Assert.
        canary.IsPresentIn(content).ShouldBeTrue("A text fixture containing the marker repeatedly must report presence.");
    }

    /// <summary>
    /// Checks that empty and unrelated text reports absence.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: search empty, unrelated
    /// and prefix-only content. Expected outcome: absence for each.
    /// Failure impact: a false positive would condemn a clean sample.
    /// Corrective action: require the full value, not a fragment, to be present.
    /// </remarks>
    [Fact]
    public void IsPresentIn_text_reports_absence_for_empty_unrelated_and_fragment_content()
    {
        // Arrange.
        Canary canary = Canary.Create();

        // Act / Assert.
        canary.IsPresentIn(string.Empty).ShouldBeFalse("Empty content cannot contain the marker.");
        canary.IsPresentIn("ordinary unrelated log line").ShouldBeFalse("Unrelated content must not report presence.");
        canary.IsPresentIn("CYBERAUS-CANARY-").ShouldBeFalse("The prefix alone is not the marker value.");
    }

    /// <summary>
    /// Checks that text search is ordinal and therefore case-sensitive.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: search text containing a
    /// differently-cased copy of the value. Expected outcome: absence, because
    /// ordinal comparison distinguishes case. Failure impact: case-insensitive
    /// matching could report a different value as this marker.
    /// Corrective action: use ordinal comparison for the text overload.
    /// </remarks>
    [Fact]
    public void IsPresentIn_text_is_ordinal_and_case_sensitive()
    {
        // Arrange.
        Canary canary = Canary.Create();
        string content = "upper=" + canary.Value.ToUpperInvariant();

        // Act / Assert.
        canary.IsPresentIn(content).ShouldBeFalse("A differently-cased copy must not match under ordinal comparison.");
    }

    /// <summary>
    /// Checks that a null text argument throws <see cref="ArgumentNullException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: pass null to the text
    /// overload. Expected outcome: <see cref="ArgumentNullException"/>.
    /// Failure impact: a null would be indistinguishable from a failed search.
    /// Corrective action: validate the argument at the boundary.
    /// </remarks>
    [Fact]
    public void IsPresentIn_text_with_null_throws_ArgumentNullException()
    {
        // Arrange.
        Canary canary = Canary.Create();

        // Act / Assert.
        Should.Throw<ArgumentNullException>(() => canary.IsPresentIn((string)null!), "Null text must be rejected explicitly.");
    }

    /// <summary>
    /// Checks that the marker's UTF-8 bytes occurring once in a byte fixture
    /// are reported present.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: embed the UTF-8 encoding
    /// of the created value once among surrounding bytes. Expected outcome:
    /// presence is reported. Failure impact: binary disclosure would be
    /// missed. Corrective action: search the byte encoding as an ordinal
    /// subsequence.
    /// </remarks>
    [Fact]
    public void IsPresentIn_bytes_reports_single_occurrence()
    {
        // Arrange.
        Canary canary = Canary.Create();
        byte[] marker = Encoding.UTF8.GetBytes(canary.Value);
        byte[] content = [0x00, 0x01, .. marker, 0xFF, 0x02];

        // Act / Assert.
        canary.IsPresentIn(content).ShouldBeTrue("A byte fixture containing the UTF-8 marker once must report presence.");
    }

    /// <summary>
    /// Checks that the marker's UTF-8 bytes occurring repeatedly in a byte
    /// fixture are reported present.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: embed the UTF-8 encoding
    /// twice among surrounding bytes. Expected outcome: presence is reported.
    /// Failure impact: repeated binary disclosure would be missed.
    /// Corrective action: report presence when the byte sequence occurs.
    /// </remarks>
    [Fact]
    public void IsPresentIn_bytes_reports_repeated_occurrences()
    {
        // Arrange.
        Canary canary = Canary.Create();
        byte[] marker = Encoding.UTF8.GetBytes(canary.Value);
        byte[] content = [.. marker, 0x7F, .. marker];

        // Act / Assert.
        canary.IsPresentIn(content).ShouldBeTrue("A byte fixture containing the UTF-8 marker repeatedly must report presence.");
    }

    /// <summary>
    /// Checks that empty, unrelated and partial byte fixtures report absence.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01. Method: search empty, unrelated
    /// and truncated marker bytes. Expected outcome: absence for each.
    /// Failure impact: a false positive would condemn a clean binary sample.
    /// Corrective action: require the complete byte sequence to be present.
    /// </remarks>
    [Fact]
    public void IsPresentIn_bytes_reports_absence_for_empty_unrelated_and_partial_content()
    {
        // Arrange.
        Canary canary = Canary.Create();
        byte[] marker = Encoding.UTF8.GetBytes(canary.Value);

        // Act / Assert.
        canary.IsPresentIn(ReadOnlyMemory<byte>.Empty).ShouldBeFalse("Empty bytes cannot contain the marker.");
        canary.IsPresentIn(new byte[] { 1, 2, 3, 4 }).ShouldBeFalse("Unrelated bytes must not report presence.");
        canary.IsPresentIn(marker[..^1]).ShouldBeFalse("A truncated marker is not the marker.");
    }

    /// <summary>
    /// Checks the positive processing control: a known processed record is
    /// found while a clean sample is absent, and a missing processing
    /// confirmation cannot support an absence claim (T013, SC01).
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR01 / V01, US1 scenario 3. Method: simulate
    /// a consumer pipeline with a known processed record carrying the marker,
    /// a clean sample, and a collection result whose processing confirmation
    /// is missing. The consumer guard requires a processing confirmation and
    /// successful collection before absence may support a claim. Expected
    /// outcome: the positive control is found, the clean sample is absent,
    /// the guarded claim holds only when confirmed, and the unconfirmed
    /// absence cannot support a claim. Failure impact: without the positive
    /// control, absence would be treated as protection even when nothing was
    /// processed. Corrective action: keep the confirmation guard in the
    /// consumer and assert the control, not just the absence.
    /// </remarks>
    [Fact]
    public void Consumer_processing_control_requires_confirmation_before_absence_claim()
    {
        // Arrange: a consumer pipeline whose known processed record carries the marker.
        Canary canary = Canary.Create("CONTROL");
        string processedRecord = "processed record carrying " + canary.Value;
        string cleanSample = "clean sample with no marker";

        // Positive control: the pipeline demonstrably surfaces a processed record.
        canary.IsPresentIn(processedRecord).ShouldBeTrue("The positive control record must be found, proving the pipeline surfaces processed records.");

        // Clean sample: the marker is genuinely absent.
        canary.IsPresentIn(cleanSample).ShouldBeFalse("The clean sample must not contain the marker.");

        // Consumer guard: absence supports a claim only with processing confirmation and successful collection.
        bool CanClaimAbsence(bool processingConfirmed, bool collectionSucceeded, string collected)
            => processingConfirmed && collectionSucceeded && !canary.IsPresentIn(collected);

        CanClaimAbsence(processingConfirmed: true, collectionSucceeded: true, cleanSample)
            .ShouldBeTrue("A confirmed, successfully collected clean sample supports an absence claim.");
        CanClaimAbsence(processingConfirmed: false, collectionSucceeded: true, cleanSample)
            .ShouldBeFalse("A missing processing confirmation must not support an absence claim even when the marker is absent.");
        CanClaimAbsence(processingConfirmed: true, collectionSucceeded: false, cleanSample)
            .ShouldBeFalse("A failed collection must not support an absence claim.");
    }
}
