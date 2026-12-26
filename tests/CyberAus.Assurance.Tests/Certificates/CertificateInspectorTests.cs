using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography.X509Certificates;
using CyberAus.Assurance.Certificates;
using Microsoft.Extensions.Time.Testing;
using Shouldly;
using Xunit;

namespace CyberAus.Assurance.Tests.Certificates;

/// <summary>
/// Tests for <see cref="CertificateInspector"/> against controlled TLS endpoints.
/// </summary>
/// <remarks>
/// What is checked: retrieval of the served certificate and chain, trust,
/// hostname and time evaluated separately, remaining lifetime at boundaries,
/// transport failure and cancellation. Originating requirement: FR07 / I03.
/// Verification method: serve a fixture certificate over loopback TLS and
/// compare observations with the fixture's independently known thumbprint,
/// issuer, names and dates; control time with a fake clock. Expected
/// outcome: observations match the fixture; an untrusted issuer, mismatched
/// name, expired or future-dated certificate is reported as such. Failure
/// impact: misread certificate state could certify an insecure endpoint.
/// Corrective action: evaluate each property independently.
/// </remarks>
[Trait("Requirement", "FR07")]
[Trait("Category", "Inspection")]
[Trait("TestType", "Integration")]
[Trait("Component", "CertificateInspector")]
public sealed class CertificateInspectorTests : IDisposable
{
    private readonly CertificateFixture _fixture = new();
    private readonly List<TcpListener> _listeners = [];
    private readonly CancellationTokenSource _stop = new();

    /// <summary>
    /// Releases listeners and fixture certificates.
    /// </summary>
    public void Dispose()
    {
        _stop.Cancel();
        foreach (TcpListener listener in _listeners)
        {
            listener.Stop();
        }

        _stop.Dispose();
        _fixture.Dispose();
    }

    /// <summary>
    /// Starts a loopback TLS endpoint serving the certificate.
    /// </summary>
    /// <param name="certificate">Certificate to present.</param>
    /// <returns>The endpoint URI.</returns>
    private Uri Serve(X509Certificate2 certificate)
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        _listeners.Add(listener);
        _ = Task.Run(async () =>
        {
            while (!_stop.IsCancellationRequested)
            {
                try
                {
                    using TcpClient client = await listener.AcceptTcpClientAsync(_stop.Token);
                    using var ssl = new SslStream(client.GetStream());
                    await ssl.AuthenticateAsServerAsync(certificate);
                }
                catch (Exception)
                {
                    // Clients that abort the handshake or shutdown end the loop iteration only.
                }
            }
        });
        return new Uri($"https://localhost:{((IPEndPoint)listener.LocalEndpoint).Port}/");
    }

    /// <summary>
    /// Checks that retrieval returns exactly the served certificate.
    /// </summary>
    /// <remarks>
    /// Method: serve a fixture certificate and compare thumbprints.
    /// Expected outcome: identical thumbprint and subject. Failure impact:
    /// inspecting a different certificate than the endpoint serves.
    /// Corrective action: take the certificate from the handshake.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetCertificateAsync_returns_served_certificate()
    {
        X509Certificate2 authority = _fixture.CreateAuthority("Test CA");
        X509Certificate2 server = _fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30));
        Uri endpoint = Serve(server);

        using X509Certificate2 observed = await new CertificateInspector().GetCertificateAsync(endpoint);

        observed.Thumbprint.ShouldBe(server.Thumbprint, "The observed certificate must be the one the endpoint serves.");
        observed.Issuer.ShouldBe(authority.Subject, "The issuer must be the fixture authority.");
    }

    /// <summary>
    /// Checks that the chain is returned with its real trust status.
    /// </summary>
    /// <remarks>
    /// Method: obtain the chain of a certificate issued by a private
    /// authority absent from the system store. Expected outcome: a chain
    /// is returned whose status reports an untrusted or incomplete chain. Failure impact:
    /// hiding an untrusted chain. Corrective action: return the built
    /// chain with its status.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task GetChainAsync_returns_chain_with_untrusted_status()
    {
        _fixture.CreateAuthority("Test CA");
        X509Certificate2 server = _fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30));
        Uri endpoint = Serve(server);

        using X509Chain chain = await new CertificateInspector().GetChainAsync(endpoint);

        chain.ChainElements[0].Certificate.Thumbprint.ShouldBe(server.Thumbprint, "The chain must start at the served certificate.");
        chain.ChainStatus.ShouldContain(s => (s.Status & (X509ChainStatusFlags.UntrustedRoot | X509ChainStatusFlags.PartialChain)) != 0, "An issuer unknown to the system store must be reported as untrusted or incomplete.");
    }

    /// <summary>
    /// Checks a trusted issuer with a matching hostname.
    /// </summary>
    /// <remarks>
    /// Method: supply the fixture authority as trusted root and the served
    /// name. Expected outcome: trusted, valid and matching with no errors.
    /// Failure impact: a valid endpoint rejected. Corrective action:
    /// honour the policy's trust anchors.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task ValidateAsync_accepts_trusted_matching_certificate()
    {
        X509Certificate2 authority = _fixture.CreateAuthority("Test CA");
        Uri endpoint = Serve(_fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30)));

        CertificateValidation result = await new CertificateInspector().ValidateAsync(endpoint, new CertificatePolicy("localhost", [authority]));

        result.IsTrusted.ShouldBeTrue("The issuer is a trusted root.");
        result.MatchesHostname.ShouldBeTrue("The name is in the SAN.");
        result.IsExpired.ShouldBeFalse("The certificate is within its validity period.");
        result.IsNotYetValid.ShouldBeFalse("The certificate has started.");
        result.Errors.ShouldBe(SslPolicyErrors.None, "Nothing should be reported wrong.");
    }

    /// <summary>
    /// Checks untrusted issuer and hostname mismatch are reported independently.
    /// </summary>
    /// <remarks>
    /// Method: validate with no trusted anchor (system trust) against a
    /// different expected name. Expected outcome: untrusted and mismatched
    /// with both policy errors. Failure impact: one failure masking
    /// another. Corrective action: evaluate trust and name separately.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task ValidateAsync_reports_untrusted_issuer_and_name_mismatch()
    {
        _fixture.CreateAuthority("Test CA");
        Uri endpoint = Serve(_fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30)));

        CertificateValidation result = await new CertificateInspector().ValidateAsync(endpoint, new CertificatePolicy("other.example", []));

        result.IsTrusted.ShouldBeFalse("The private authority is not in the system store.");
        result.MatchesHostname.ShouldBeFalse("The expected name is not served.");
        result.Errors.ShouldBe(SslPolicyErrors.RemoteCertificateChainErrors | SslPolicyErrors.RemoteCertificateNameMismatch, "Both failures must be reported.");
        result.ChainStatus.ShouldNotBeEmpty("Chain observations must be preserved.");
    }

    /// <summary>
    /// Checks expired and future-dated certificates under a controlled clock.
    /// </summary>
    /// <remarks>
    /// Method: validate a fixture expired certificate, then a valid one
    /// with the clock before its start. Expected outcome: expired, then
    /// not yet valid, while trust is unaffected. Failure impact: time
    /// problems conflated with trust. Corrective action: evaluate time
    /// separately.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task ValidateAsync_reports_expired_and_future_dated_separately_from_trust()
    {
        X509Certificate2 authority = _fixture.CreateAuthority("Test CA");
        Uri expiredEndpoint = Serve(_fixture.CreateExpiredCertificate("localhost"));
        Uri validEndpoint = Serve(_fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30)));
        var policy = new CertificatePolicy("localhost", [authority]);

        CertificateValidation expired = await new CertificateInspector().ValidateAsync(expiredEndpoint, policy);
        var early = new FakeTimeProvider(DateTimeOffset.UtcNow.AddDays(-10));
        CertificateValidation future = await new CertificateInspector(early).ValidateAsync(validEndpoint, policy);

        expired.IsExpired.ShouldBeTrue("The fixture certificate is past its end date.");
        expired.IsTrusted.ShouldBeTrue("Expiry must not change trust of the issuer.");
        future.IsNotYetValid.ShouldBeTrue("The clock precedes the start of validity.");
        future.IsExpired.ShouldBeFalse("A future-dated certificate is not expired.");
    }

    /// <summary>
    /// Checks remaining lifetime at and beyond the expiry boundary.
    /// </summary>
    /// <remarks>
    /// Method: advance a fake clock to one minute before, at and after
    /// NotAfter. Expected outcome: +1 minute, zero, then negative.
    /// Failure impact: expiry misjudged at the boundary. Corrective
    /// action: compute from NotAfter in UTC.
    /// </remarks>
    [Fact]
    public void GetRemainingLifetime_tracks_boundary()
    {
        _fixture.CreateAuthority("Test CA");
        X509Certificate2 certificate = _fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30));
        DateTimeOffset notAfter = certificate.NotAfter.ToUniversalTime();
        var clock = new FakeTimeProvider(notAfter.AddMinutes(-1));
        var inspector = new CertificateInspector(clock);

        inspector.GetRemainingLifetime(certificate).ShouldBe(TimeSpan.FromMinutes(1), "One minute remains.");
        clock.SetUtcNow(notAfter);
        inspector.GetRemainingLifetime(certificate).ShouldBe(TimeSpan.Zero, "Nothing remains at expiry.");
        clock.Advance(TimeSpan.FromMinutes(1));
        inspector.GetRemainingLifetime(certificate).ShouldBe(TimeSpan.FromMinutes(-1), "Lifetime is negative after expiry.");
    }

    /// <summary>
    /// Checks hostname matching rules.
    /// </summary>
    /// <remarks>
    /// Method: match exact, case-insensitive, wildcard and wrong names.
    /// Expected outcome: only SAN-listed names and single-label wildcards
    /// match. Failure impact: wrong host accepted. Corrective action:
    /// restrict wildcards to one left-most label.
    /// </remarks>
    /// <param name="hostname">Name to match.</param>
    /// <param name="expected">Expected match result.</param>
    [Theory]
    [InlineData("api.example.test", true)]
    [InlineData("API.EXAMPLE.TEST", true)]
    [InlineData("www.wild.test", true)]
    [InlineData("a.b.wild.test", false)]
    [InlineData("wild.test", false)]
    [InlineData("other.example.test", false)]
    public void MatchesHostname_follows_san_rules(string hostname, bool expected)
    {
        using X509Certificate2 certificate = CreateWithSan("api.example.test", "*.wild.test");

        new CertificateInspector().MatchesHostname(certificate, hostname).ShouldBe(expected, $"Matching '{hostname}' against the SAN entries.");
    }

    /// <summary>
    /// Checks an unreachable endpoint fails rather than producing a result.
    /// </summary>
    /// <remarks>
    /// Method: connect to a closed loopback port. Expected outcome: a
    /// socket failure. Failure impact: transport failure read as a
    /// certificate state. Corrective action: let transport errors
    /// propagate.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task Unavailable_endpoint_fails_explicitly()
    {
        var closed = new TcpListener(IPAddress.Loopback, 0);
        closed.Start();
        int port = ((IPEndPoint)closed.LocalEndpoint).Port;
        closed.Stop();

        await Should.ThrowAsync<SocketException>(
            () => new CertificateInspector().GetCertificateAsync(new Uri($"https://localhost:{port}/")),
            "An unreachable endpoint must not yield a certificate result.");
    }

    /// <summary>
    /// Checks cancellation and argument validation.
    /// </summary>
    /// <remarks>
    /// Method: pass a cancelled token, a null endpoint and a null policy.
    /// Expected outcome: OperationCanceledException and
    /// ArgumentNullException. Failure impact: ignored cancellation or
    /// silent defaults. Corrective action: honour the token and validate
    /// inputs.
    /// </remarks>
    /// <returns>A task that completes when the check ends.</returns>
    [Fact]
    public async Task Cancellation_and_invalid_arguments_fail_explicitly()
    {
        _fixture.CreateAuthority("Test CA");
        Uri endpoint = Serve(_fixture.CreateServerCertificate("localhost", TimeSpan.FromDays(30)));
        var inspector = new CertificateInspector();
        using var cancelled = new CancellationTokenSource();
        await cancelled.CancelAsync();

        await Should.ThrowAsync<OperationCanceledException>(() => inspector.GetCertificateAsync(endpoint, cancelled.Token), "A cancelled token must stop retrieval.");
        await Should.ThrowAsync<ArgumentNullException>(() => inspector.GetCertificateAsync(null!), "A null endpoint is invalid.");
        await Should.ThrowAsync<ArgumentNullException>(() => inspector.ValidateAsync(endpoint, null!), "A null policy is invalid.");
    }

    /// <summary>
    /// Creates a self-signed certificate with the given DNS names.
    /// </summary>
    /// <param name="names">DNS subject alternative names.</param>
    /// <returns>The certificate.</returns>
    private static X509Certificate2 CreateWithSan(params string[] names)
    {
        using var key = System.Security.Cryptography.RSA.Create(2048);
        var request = new CertificateRequest("CN=unused", key, System.Security.Cryptography.HashAlgorithmName.SHA256, System.Security.Cryptography.RSASignaturePadding.Pkcs1);
        var san = new SubjectAlternativeNameBuilder();
        foreach (string name in names)
        {
            san.AddDnsName(name);
        }

        request.CertificateExtensions.Add(san.Build());
        return request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));
    }
}
