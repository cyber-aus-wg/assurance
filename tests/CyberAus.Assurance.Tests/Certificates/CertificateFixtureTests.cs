using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using CyberAus.Assurance.Certificates;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Certificates;

/// <summary>
/// Tests for <see cref="CertificateFixture"/> certificate material and disposal.
/// </summary>
/// <remarks>
/// What is checked: authority, server, client and expired certificate
/// identity, purpose (EKU), subject alternative names and validity periods
/// verified independently with .NET facilities; future-dated, untrusted
/// issuer and wrong-hostname conditions; disposal including exceptional
/// cleanup (T021, T023, FR04, V04). Why it exists: certificate inspection
/// (301) depends on fixtures whose intended state is proven before use.
/// Verification method: inspect extensions, dates and chain building with
/// <see cref="X509Certificate2"/> and <see cref="X509Chain"/> directly,
/// never through the fixture's own claims. Expected outcome: each created
/// certificate carries the documented subject, purpose and period, chains
/// build only against its own authority, and disposal releases owned
/// certificates. Failure impact: a mis-issued fixture would make later
/// inspection results meaningless. Corrective action: fix issuance so the
/// independent checks pass.
/// </remarks>
[Trait("Requirement", "FR04")]
[Trait("Category", "Verification")]
[Trait("TestType", "Unit")]
[Trait("Component", "CertificateFixture")]
[Trait("Platform", "Linux")]
public sealed class CertificateFixtureTests
{
    /// <summary>
    /// Extracts DNS names from the certificate's subject alternative name extension.
    /// </summary>
    /// <param name="certificate">Certificate to inspect.</param>
    /// <returns>DNS names present in the SAN extension.</returns>
    private static IReadOnlyList<string> DnsNames(X509Certificate2 certificate)
    {
        var extension = certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().Single();
        return extension.EnumerateDnsNames().ToArray();
    }

    /// <summary>
    /// Extracts enhanced key usage OIDs from the certificate.
    /// </summary>
    /// <param name="certificate">Certificate to inspect.</param>
    /// <returns>EKU OIDs present on the certificate.</returns>
    private static IReadOnlyList<string> EnhancedKeyUsages(X509Certificate2 certificate)
    {
        var extension = certificate.Extensions.OfType<X509EnhancedKeyUsageExtension>().Single();
        // OidCollection is a non-generic IEnumerable; enumerate it directly.
        var usages = new List<string>();
        foreach (Oid oid in extension.EnhancedKeyUsages)
        {
            usages.Add(oid.Value);
        }

        return usages;
    }

    /// <summary>
    /// Checks that the authority is self-signed with the given common name,
    /// CA basic constraints and a one-year period starting a day in the past.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: create an authority and
    /// inspect subject, issuer, basic constraints and dates against
    /// independently captured bounds. Expected outcome: self-signed CA with
    /// NotBefore about one day ago and NotAfter about one year ahead.
    /// Failure impact: a non-CA or mis-dated authority would fail chain
    /// building for every issued certificate. Corrective action: issue the
    /// authority as a self-signed CA with the documented period.
    /// </remarks>
    [Fact]
    public void CreateAuthority_creates_self_signed_ca_with_documented_period()
    {
        // Arrange.
        DateTimeOffset before = DateTimeOffset.UtcNow;
        using var fixture = new CertificateFixture();

        // Act.
        X509Certificate2 authority = fixture.CreateAuthority("Test Root");

        // Assert.
        authority.Subject.ShouldBe("CN=Test Root", "The authority subject must carry the supplied name.");
        authority.Issuer.ShouldBe(authority.Subject, "The authority must be self-signed.");
        var constraints = authority.Extensions.OfType<X509BasicConstraintsExtension>().Single();
        constraints.CertificateAuthority.ShouldBeTrue("The authority must carry CA basic constraints.");
        authority.NotBefore.ToUniversalTime().ShouldBeInRange(
            before.AddDays(-1).AddMinutes(-2).UtcDateTime, before.AddDays(-1).AddMinutes(2).UtcDateTime,
            "The authority must start about one day in the past.");
        authority.NotAfter.ToUniversalTime().ShouldBeInRange(
            before.AddDays(365).AddMinutes(-2).UtcDateTime, before.AddDays(365).AddMinutes(2).UtcDateTime,
            "The authority must end about one year ahead.");
    }

    /// <summary>
    /// Checks that a server certificate carries the hostname as a DNS SAN,
    /// server-authentication EKU, the authority as issuer and the documented
    /// validity period.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: create authority and
    /// server certificate, then inspect SAN, EKU, issuer and dates
    /// independently. Expected outcome: SAN contains only the hostname,
    /// EKU is server authentication, and NotAfter is about one hour ahead.
    /// Failure impact: a wrong SAN or EKU would make hostname and purpose
    /// checks fail for a correctly issued certificate. Corrective action:
    /// issue server certificates with the documented SAN, EKU and period.
    /// </remarks>
    [Fact]
    public void CreateServerCertificate_carries_hostname_san_server_eku_and_period()
    {
        // Arrange.
        DateTimeOffset before = DateTimeOffset.UtcNow;
        using var fixture = new CertificateFixture();
        X509Certificate2 authority = fixture.CreateAuthority("Test Root");

        // Act.
        X509Certificate2 server = fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1));

        // Assert.
        DnsNames(server).ShouldBe(new[] { "api.example.test" }, "The server certificate must carry the hostname as a DNS SAN.");
        EnhancedKeyUsages(server).ShouldContain("1.3.6.1.5.5.7.3.1", "The server certificate must carry the server-authentication EKU.");
        server.Issuer.ShouldBe(authority.Subject, "The server certificate must be issued by the fixture authority.");
        server.NotBefore.ToUniversalTime().ShouldBeInRange(
            before.AddDays(-1).AddMinutes(-2).UtcDateTime, before.AddDays(-1).AddMinutes(2).UtcDateTime,
            "The server certificate must start about one day in the past.");
        server.NotAfter.ToUniversalTime().ShouldBeInRange(
            before.AddHours(1).AddMinutes(-2).UtcDateTime, before.AddHours(1).AddMinutes(2).UtcDateTime,
            "The server certificate must end one lifetime ahead.");
        server.HasPrivateKey.ShouldBeTrue("The fixture-owned server certificate must retain its private key.");
    }

    /// <summary>
    /// Checks that a client certificate carries the supplied common name,
    /// client-authentication EKU and the documented validity period.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: create authority and
    /// client certificate, then inspect subject, EKU and dates
    /// independently. Expected outcome: CN equals the supplied name, EKU
    /// is client authentication, and the period matches the lifetime.
    /// Failure impact: a wrong identity or purpose would make client
    /// authentication fixtures unusable. Corrective action: issue client
    /// certificates with the documented subject, EKU and period.
    /// </remarks>
    [Fact]
    public void CreateClientCertificate_carries_name_client_eku_and_period()
    {
        // Arrange.
        DateTimeOffset before = DateTimeOffset.UtcNow;
        using var fixture = new CertificateFixture();
        fixture.CreateAuthority("Test Root");

        // Act.
        X509Certificate2 client = fixture.CreateClientCertificate("device-7", TimeSpan.FromDays(2));

        // Assert.
        client.Subject.ShouldBe("CN=device-7", "The client certificate must carry the supplied name.");
        EnhancedKeyUsages(client).ShouldContain("1.3.6.1.5.5.7.3.2", "The client certificate must carry the client-authentication EKU.");
        client.NotAfter.ToUniversalTime().ShouldBeInRange(
            before.AddDays(2).AddMinutes(-2).UtcDateTime, before.AddDays(2).AddMinutes(2).UtcDateTime,
            "The client certificate must end two days ahead.");
    }

    /// <summary>
    /// Checks that an expired certificate is already out of validity with a
    /// server-authentication EKU and the requested hostname.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: create the expired
    /// certificate and inspect its dates, SAN and EKU. Expected outcome:
    /// NotAfter is in the past, NotBefore precedes it, and the period
    /// spans roughly two days ago to one day ago. Failure impact: an
    /// expired fixture that is still valid would not exercise expiry
    /// handling. Corrective action: issue expired material with the
    /// documented past period.
    /// </remarks>
    [Fact]
    public void CreateExpiredCertificate_is_out_of_validity_with_server_purpose()
    {
        // Arrange.
        DateTimeOffset now = DateTimeOffset.UtcNow;
        using var fixture = new CertificateFixture();
        fixture.CreateAuthority("Test Root");

        // Act.
        X509Certificate2 expired = fixture.CreateExpiredCertificate("old.example.test");

        // Assert.
        expired.NotAfter.ToUniversalTime().ShouldBeLessThan(now.UtcDateTime, "The expired certificate must already be out of validity.");
        expired.NotBefore.ToUniversalTime().ShouldBeLessThan(expired.NotAfter.ToUniversalTime(), "The expired period must start before it ends.");
        expired.NotAfter.ToUniversalTime().ShouldBeInRange(
            now.AddDays(-1).AddMinutes(-2).UtcDateTime, now.AddDays(-1).AddMinutes(2).UtcDateTime,
            "The expired certificate must have ended about one day ago.");
        DnsNames(expired).ShouldContain("old.example.test", "The expired certificate must carry its hostname SAN.");
        EnhancedKeyUsages(expired).ShouldContain("1.3.6.1.5.5.7.3.1", "The expired certificate must carry the server-authentication EKU.");
    }

    /// <summary>
    /// Checks that a server certificate chains against its own authority
    /// and fails against a different authority.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04 (SC04 untrusted issuer). Method:
    /// build an <see cref="X509Chain"/> with a custom root trust store
    /// containing first the issuing authority, then a different authority.
    /// Expected outcome: the chain builds only against the issuing
    /// authority. Failure impact: an untrusted-issuer fixture that still
    /// chains would hide trust failures. Corrective action: issue
    /// certificates solely from the fixture authority.
    /// </remarks>
    [Fact]
    public void Server_certificate_chains_only_against_its_own_authority()
    {
        // Arrange.
        using var fixture = new CertificateFixture();
        X509Certificate2 authority = fixture.CreateAuthority("Issuing Root");
        X509Certificate2 server = fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1));

        using var otherFixture = new CertificateFixture();
        X509Certificate2 otherAuthority = otherFixture.CreateAuthority("Other Root");

        bool BuildAgainst(X509Certificate2 trustedRoot)
        {
            using var chain = new X509Chain();
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            chain.ChainPolicy.CustomTrustStore.Add(trustedRoot);
            chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
            return chain.Build(server);
        }

        // Act / Assert.
        BuildAgainst(authority).ShouldBeTrue("The server certificate must chain against its issuing authority.");
        BuildAgainst(otherAuthority).ShouldBeFalse("The server certificate must not chain against a different authority.");
    }

    /// <summary>
    /// Checks that a future-dated certificate built directly with
    /// <see cref="CertificateRequest"/> is not yet valid, demonstrating the
    /// future-dated condition without a public fixture method.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04 (SC04 future-dated). Method:
    /// build a self-signed certificate with NotBefore one day ahead using
    /// .NET facilities only, then inspect its validity window. Expected
    /// outcome: NotBefore is in the future and the certificate is not yet
    /// valid. Failure impact: a future-dated case that is already valid
    /// would not exercise not-yet-valid handling. Corrective action:
    /// supply future-dated material with a future NotBefore.
    /// </remarks>
    [Fact]
    public void Future_dated_certificate_built_directly_is_not_yet_valid()
    {
        // Arrange.
        DateTimeOffset now = DateTimeOffset.UtcNow;
        using var key = RSA.Create(2048);
        var request = new CertificateRequest("CN=future.example.test", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);

        // Act.
        using X509Certificate2 future = request.CreateSelfSigned(now.AddDays(1), now.AddDays(2));

        // Assert.
        future.NotBefore.ToUniversalTime().ShouldBeGreaterThan(now.UtcDateTime, "A future-dated certificate must start in the future.");
        future.NotAfter.ToUniversalTime().ShouldBeGreaterThan(future.NotBefore.ToUniversalTime(), "The future period must end after it starts.");
    }

    /// <summary>
    /// Checks that a server certificate for one hostname does not carry a
    /// different hostname in its SAN, demonstrating the wrong-hostname
    /// condition independently.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04 (SC04 wrong hostname). Method:
    /// create a certificate for one hostname and inspect its SAN list.
    /// Expected outcome: the requested hostname is present and a different
    /// hostname is absent. Failure impact: a fixture carrying every
    /// hostname would hide hostname mismatch failures. Corrective action:
    /// issue exactly the requested hostname SAN.
    /// </remarks>
    [Fact]
    public void Server_certificate_for_one_hostname_does_not_cover_another()
    {
        // Arrange.
        using var fixture = new CertificateFixture();
        fixture.CreateAuthority("Test Root");

        // Act.
        X509Certificate2 server = fixture.CreateServerCertificate("expected.example.test", TimeSpan.FromHours(1));

        // Assert.
        DnsNames(server).ShouldContain("expected.example.test", "The certificate must cover its requested hostname.");
        DnsNames(server).ShouldNotContain("other.example.test", "The certificate must not cover a different hostname.");
    }

    /// <summary>
    /// Checks that disposing the fixture releases owned certificates and
    /// that creation after disposal throws
    /// <see cref="ObjectDisposedException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: create authority and
    /// server certificate, dispose the fixture, then inspect certificate
    /// handles and attempt further creation. Expected outcome: handles are
    /// released and creation throws ObjectDisposedException. Failure
    /// impact: leaked private keys would outlive the test. Corrective
    /// action: dispose every owned certificate exactly once.
    /// </remarks>
    [Fact]
    public void Dispose_releases_owned_certificates_and_blocks_further_creation()
    {
        // Arrange.
        var fixture = new CertificateFixture();
        X509Certificate2 authority = fixture.CreateAuthority("Test Root");
        X509Certificate2 server = fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1));

        // Act.
        fixture.Dispose();

        // Assert.
        authority.Handle.ShouldBe(IntPtr.Zero, "Disposing the fixture must release the authority certificate.");
        server.Handle.ShouldBe(IntPtr.Zero, "Disposing the fixture must release the server certificate.");
        Should.Throw<ObjectDisposedException>(() => fixture.CreateAuthority("Late Root"), "Creation after disposal must throw ObjectDisposedException.");
    }

    /// <summary>
    /// Checks that disposal is idempotent.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: dispose the same
    /// fixture twice. Expected outcome: no exception. Failure impact: a
    /// double dispose would fail tests that clean up defensively.
    /// Corrective action: guard disposal against repeated calls.
    /// </remarks>
    [Fact]
    public void Dispose_is_idempotent()
    {
        // Arrange.
        var fixture = new CertificateFixture();
        fixture.CreateAuthority("Test Root");

        // Act / Assert.
        fixture.Dispose();
        Should.NotThrow(() => fixture.Dispose(), "A second disposal must be harmless.");
    }

    /// <summary>
    /// Checks that cleanup still runs when setup throws between creation
    /// and disposal.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04 (exceptional cleanup). Method:
    /// create a certificate, throw in setup, dispose in a finally block,
    /// then verify the certificate was released. Expected outcome: the
    /// handle is released despite the exception. Failure impact: an
    /// interrupted setup would leak private key material. Corrective
    /// action: keep disposal unconditional in the fixture contract.
    /// </remarks>
    [Fact]
    public void Dispose_runs_after_exceptional_setup()
    {
        // Arrange.
        var fixture = new CertificateFixture();
        X509Certificate2? server = null;

        // Act.
        try
        {
            fixture.CreateAuthority("Test Root");
            server = fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1));
            throw new InvalidOperationException("simulated setup failure");
        }
        catch (InvalidOperationException)
        {
            // Expected: the setup failure itself is not under test.
        }
        finally
        {
            fixture.Dispose();
        }

        // Assert.
        server.ShouldNotBeNull("The server certificate must have been created before the simulated failure.");
        server!.Handle.ShouldBe(IntPtr.Zero, "Disposal in finally must release the certificate even after a setup exception.");
    }

    /// <summary>
    /// Checks that a public export of a fixture certificate contains no
    /// private key material.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: export a fixture
    /// certificate as DER and re-import it. Expected outcome: the
    /// re-imported certificate has no private key. Failure impact:
    /// private material leaking into published output would expose test
    /// keys. Corrective action: never export private keys from fixtures.
    /// </remarks>
    [Fact]
    public void Public_export_of_fixture_certificate_contains_no_private_key()
    {
        // Arrange.
        using var fixture = new CertificateFixture();
        fixture.CreateAuthority("Test Root");
        X509Certificate2 server = fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1));

        // Act.
        byte[] der = server.Export(X509ContentType.Cert);
        using var reimported = X509Certificate2.CreateFromPem("-----BEGIN CERTIFICATE-----\n"
            + Convert.ToBase64String(der, Base64FormattingOptions.InsertLineBreaks)
            + "\n-----END CERTIFICATE-----");

        // Assert.
        reimported.HasPrivateKey.ShouldBeFalse("A public export must not carry private key material.");
        reimported.Subject.ShouldBe(server.Subject, "The public export must describe the same certificate.");
    }

    /// <summary>
    /// Checks that invalid names and non-positive lifetimes are rejected.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: attempt creation with
    /// null or empty names and zero or negative lifetimes. Expected
    /// outcome: ArgumentException or ArgumentOutOfRangeException as
    /// appropriate. Failure impact: a blank identity or empty period
    /// would create meaningless fixtures. Corrective action: validate
    /// inputs at the boundary.
    /// </remarks>
    [Fact]
    public void Creation_with_invalid_arguments_is_rejected()
    {
        // Arrange.
        using var fixture = new CertificateFixture();

        // Act / Assert.
        Should.Throw<ArgumentException>(() => fixture.CreateAuthority(""), "An empty authority name must be rejected.");
        Should.Throw<ArgumentException>(() => fixture.CreateAuthority(null!), "A null authority name must be rejected.");
        fixture.CreateAuthority("Test Root");
        Should.Throw<ArgumentOutOfRangeException>(
            () => fixture.CreateServerCertificate("api.example.test", TimeSpan.Zero),
            "A non-positive server lifetime must be rejected.");
        Should.Throw<ArgumentOutOfRangeException>(
            () => fixture.CreateClientCertificate("device-7", TimeSpan.FromHours(-1)),
            "A negative client lifetime must be rejected.");
    }

    /// <summary>
    /// Checks that issuing without a prior authority throws
    /// <see cref="InvalidOperationException"/>.
    /// </summary>
    /// <remarks>
    /// Originating requirement: FR04 / V04. Method: request a server
    /// certificate before creating an authority. Expected outcome:
    /// InvalidOperationException, because there is no issuer. Failure
    /// impact: silently self-issuing would hide a missing authority.
    /// Corrective action: require an authority before issuing.
    /// </remarks>
    [Fact]
    public void Issuing_without_authority_throws_InvalidOperationException()
    {
        // Arrange.
        using var fixture = new CertificateFixture();

        // Act / Assert.
        Should.Throw<InvalidOperationException>(
            () => fixture.CreateServerCertificate("api.example.test", TimeSpan.FromHours(1)),
            "Issuing without an authority must fail explicitly.");
    }
}
