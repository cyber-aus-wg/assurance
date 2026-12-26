using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using CyberAus.Assurance.Certificates;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Certificates;

/// <summary>
/// Data tests for <see cref="CertificateValidation"/> and <see cref="CertificatePolicy"/>.
/// </summary>
/// <remarks>
/// What is checked: construction, validation, defensive copying, equality
/// and the distinctness of trust, expiry, hostname and chain observations.
/// Originating requirement: FR07 / I03. Verification method: construct
/// directly and inspect. Expected outcome: each condition stays
/// independently observable; no condition implies another. Failure impact:
/// conflated conditions would hide the reason a certificate failed.
/// Corrective action: keep the fields independent and copy collections.
/// </remarks>
[Trait("Requirement", "FR07")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Unit")]
[Trait("Component", "CertificateInspector")]
[Trait("Platform", "Linux")]
public sealed class CertificateObservationTests
{
    /// <summary>
    /// Checks that validation conditions stay independent of each other.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR07 / I03. Method: construct a validation
    /// that is trusted, not expired, and hostname-matched, then one that
    /// is untrusted and expired. Expected outcome: the fields carry their
    /// own values. Failure impact: deriving expiry from trust would hide
    /// the actual reason. Corrective action: report each observation
    /// separately.
    /// </remarks>
    [Fact]
    public void Validation_conditions_are_independent()
    {
        var valid = new CertificateValidation(true, false, false, true, SslPolicyErrors.None, []);
        valid.IsTrusted.ShouldBeTrue("A trusted validation must report trust.");
        valid.IsExpired.ShouldBeFalse("A trusted validation need not be expired.");
        valid.MatchesHostname.ShouldBeTrue("A trusted validation may still match the hostname.");

        var expired = new CertificateValidation(false, true, false, true, SslPolicyErrors.None, []);
        expired.IsExpired.ShouldBeTrue("An expired validation must report expiry independently of trust.");
        expired.IsTrusted.ShouldBeFalse("An expired validation may be untrusted for its own reason.");
    }

    /// <summary>
    /// Checks that chain statuses are defensively copied.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR07 / I03. Method: construct from a
    /// mutable list, mutate the source, and inspect the instance.
    /// Expected outcome: the instance is unchanged. Failure impact: later
    /// mutation would rewrite a validation after the fact. Corrective
    /// action: copy collections at construction.
    /// </remarks>
    [Fact]
    public void Chain_statuses_are_defensively_copied()
    {
        var statuses = new List<X509ChainStatus> { new() { Status = X509ChainStatusFlags.UntrustedRoot } };
        var validation = new CertificateValidation(false, false, false, false, SslPolicyErrors.RemoteCertificateChainErrors, statuses);
        statuses.Clear();

        validation.ChainStatus.Count.ShouldBe(1, "Mutating the source list must not change the validation.");
    }

    /// <summary>
    /// Checks that null collections are rejected.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR07 / I03. Method: construct with null
    /// chain statuses or trust roots. Expected outcome:
    /// ArgumentNullException. Failure impact: a null collection would
    /// defer a failure to a later consumer. Corrective action: validate
    /// at the boundary.
    /// </remarks>
    [Fact]
    public void Null_collections_are_rejected()
    {
        Should.Throw<ArgumentNullException>(
            () => new CertificateValidation(false, false, false, false, SslPolicyErrors.None, null!),
            "Null chain statuses must be rejected.");
        Should.Throw<ArgumentNullException>(
            () => new CertificatePolicy(null, null!),
            "Null trust roots must be rejected.");
    }

    /// <summary>
    /// Checks that equal policies compare equal and unknown hostnames stay null.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR07 / I03. Method: construct two policies
    /// with no hostname and no roots. Expected outcome: they are equal and
    /// Hostname is null. Failure impact: a default hostname would invent a
    /// requirement. Corrective action: preserve nullability.
    /// </remarks>
    [Fact]
    public void Equal_policies_compare_equal()
    {
        var first = new CertificatePolicy(null, []);
        var second = new CertificatePolicy(null, new List<X509Certificate2>());

        first.ShouldBe(second, "Identical policies must compare equal.");
        first.Hostname.ShouldBeNull("An absent hostname requirement must stay null.");
    }
}
