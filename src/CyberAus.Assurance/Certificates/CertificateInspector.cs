using System.Net.Security;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace CyberAus.Assurance.Certificates;

/// <summary>
/// Retrieves and evaluates the certificate served by a TLS endpoint.
/// </summary>
/// <remarks>
/// Retrieval is separate from validation: the handshake accepts whatever the
/// endpoint presents so that it can be observed, and trust, hostname and time
/// are then evaluated independently. Transport failures propagate unchanged
/// and are never reported as a certificate result. Revocation is not checked.
/// Evaluation time comes from the supplied <see cref="TimeProvider"/>.
/// </remarks>
public sealed class CertificateInspector
{
    private readonly TimeProvider _time;

    /// <summary>
    /// Creates an inspector that uses the system clock.
    /// </summary>
    public CertificateInspector()
        : this(TimeProvider.System)
    {
    }

    /// <summary>
    /// Creates an inspector that uses the specified clock.
    /// </summary>
    /// <param name="timeProvider">Clock used for validity and lifetime evaluation.</param>
    /// <exception cref="ArgumentNullException"><paramref name="timeProvider"/> is null.</exception>
    public CertificateInspector(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        _time = timeProvider;
    }

    /// <summary>
    /// Retrieves the leaf certificate presented by an endpoint.
    /// </summary>
    /// <param name="endpoint">TLS endpoint; the host is used as the server name.</param>
    /// <param name="cancellationToken">Token that cancels retrieval.</param>
    /// <returns>A certificate owned by the caller.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoint"/> is null.</exception>
    /// <exception cref="ArgumentException">The endpoint has no host or port.</exception>
    /// <exception cref="OperationCanceledException">Retrieval was cancelled.</exception>
    /// <exception cref="SocketException">The endpoint could not be reached.</exception>
    /// <exception cref="System.Security.Authentication.AuthenticationException">The TLS handshake failed.</exception>
    public async Task<X509Certificate2> GetCertificateAsync(Uri endpoint, CancellationToken cancellationToken = default)
    {
        (X509Certificate2 certificate, X509Certificate2[] _) = await RetrieveAsync(endpoint, cancellationToken).ConfigureAwait(false);
        return certificate;
    }

    /// <summary>
    /// Retrieves the certificate presented by an endpoint and builds its chain
    /// against the system trust store.
    /// </summary>
    /// <param name="endpoint">TLS endpoint; the host is used as the server name.</param>
    /// <param name="cancellationToken">Token that cancels retrieval.</param>
    /// <returns>
    /// A built chain, owned and to be disposed by the caller. Inspect
    /// <see cref="X509Chain.ChainStatus"/> for trust problems; an untrusted
    /// chain is returned, not hidden.
    /// </returns>
    /// <inheritdoc cref="GetCertificateAsync" path="/exception"/>
    public async Task<X509Chain> GetChainAsync(Uri endpoint, CancellationToken cancellationToken = default)
    {
        (X509Certificate2 certificate, X509Certificate2[] presented) = await RetrieveAsync(endpoint, cancellationToken).ConfigureAwait(false);
        X509Chain chain = BuildChain(certificate, presented, []);
        return chain;
    }

    /// <summary>
    /// Retrieves the certificate presented by an endpoint and evaluates it
    /// under a policy.
    /// </summary>
    /// <param name="endpoint">TLS endpoint.</param>
    /// <param name="policy">Expected host name and trust anchors.</param>
    /// <param name="cancellationToken">Token that cancels retrieval.</param>
    /// <returns>Separate trust, time and name observations.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="endpoint"/> or <paramref name="policy"/> is null.</exception>
    /// <inheritdoc cref="GetCertificateAsync" path="/exception"/>
    public async Task<CertificateValidation> ValidateAsync(Uri endpoint, CertificatePolicy policy, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(policy);
        (X509Certificate2 certificate, X509Certificate2[] presented) = await RetrieveAsync(endpoint, cancellationToken).ConfigureAwait(false);
        using (certificate)
        {
            using X509Chain chain = BuildChain(certificate, presented, policy.TrustedRoots);

            // Time is reported separately, so a trusted but expired certificate is still trusted.
            X509ChainStatusFlags trustFlags = chain.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, (all, s) => all | s.Status)
                & ~X509ChainStatusFlags.NotTimeValid;
            bool trusted = trustFlags == X509ChainStatusFlags.NoError;
            DateTimeOffset now = _time.GetUtcNow();
            bool expired = now > certificate.NotAfter.ToUniversalTime();
            bool notYetValid = now < certificate.NotBefore.ToUniversalTime();
            bool nameMatches = policy.Hostname is null || MatchesHostname(certificate, policy.Hostname);

            SslPolicyErrors errors = SslPolicyErrors.None;
            if (!trusted)
            {
                errors |= SslPolicyErrors.RemoteCertificateChainErrors;
            }

            if (!nameMatches)
            {
                errors |= SslPolicyErrors.RemoteCertificateNameMismatch;
            }

            return new CertificateValidation(trusted, expired, notYetValid, nameMatches, errors, chain.ChainStatus.ToArray());
        }
    }

    /// <summary>
    /// Returns how long a certificate remains valid.
    /// </summary>
    /// <param name="certificate">Certificate to measure.</param>
    /// <returns>The time until the certificate expires; negative once expired.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="certificate"/> is null.</exception>
    public TimeSpan GetRemainingLifetime(X509Certificate2 certificate)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        return certificate.NotAfter.ToUniversalTime() - _time.GetUtcNow();
    }

    /// <summary>
    /// Determines whether a certificate is valid for a host name.
    /// </summary>
    /// <param name="certificate">Certificate to examine.</param>
    /// <param name="hostname">Host name to match.</param>
    /// <returns>
    /// True when a DNS subject alternative name matches case-insensitively,
    /// including a single left-most <c>*.</c> wildcard label. The common name
    /// is used only when the certificate has no subject alternative names.
    /// </returns>
    /// <exception cref="ArgumentNullException"><paramref name="certificate"/> is null.</exception>
    /// <exception cref="ArgumentException"><paramref name="hostname"/> is null, empty or whitespace.</exception>
    public bool MatchesHostname(X509Certificate2 certificate, string hostname)
    {
        ArgumentNullException.ThrowIfNull(certificate);
        if (string.IsNullOrWhiteSpace(hostname))
        {
            throw new ArgumentException("The hostname must not be null, empty or whitespace.", nameof(hostname));
        }

        X509SubjectAlternativeNameExtension? san = certificate.Extensions.OfType<X509SubjectAlternativeNameExtension>().FirstOrDefault();
        IEnumerable<string> names = san is not null
            ? san.EnumerateDnsNames()
            : certificate.GetNameInfo(X509NameType.SimpleName, forIssuer: false) is { Length: > 0 } cn ? [cn] : [];

        return names.Any(name => NameMatches(name, hostname));
    }

    private static bool NameMatches(string pattern, string hostname)
    {
        if (string.Equals(pattern, hostname, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        if (!pattern.StartsWith("*.", StringComparison.Ordinal))
        {
            return false;
        }

        int dot = hostname.IndexOf('.', StringComparison.Ordinal);
        return dot > 0 && string.Equals(pattern[1..], hostname[dot..], StringComparison.OrdinalIgnoreCase);
    }

    private X509Chain BuildChain(X509Certificate2 certificate, X509Certificate2[] presented, IReadOnlyList<X509Certificate2> trustedRoots)
    {
        var chain = new X509Chain();
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        chain.ChainPolicy.VerificationTime = _time.GetUtcNow().UtcDateTime;
        foreach (X509Certificate2 extra in presented)
        {
            chain.ChainPolicy.ExtraStore.Add(extra);
        }

        if (trustedRoots.Count > 0)
        {
            chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
            foreach (X509Certificate2 root in trustedRoots)
            {
                chain.ChainPolicy.CustomTrustStore.Add(root);
            }
        }

        chain.Build(certificate);
        return chain;
    }

    private static async Task<(X509Certificate2 Leaf, X509Certificate2[] Presented)> RetrieveAsync(Uri endpoint, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(endpoint);
        if (!endpoint.IsAbsoluteUri || string.IsNullOrEmpty(endpoint.Host) || endpoint.Port <= 0)
        {
            throw new ArgumentException("The endpoint must be an absolute URI with a host and port.", nameof(endpoint));
        }

        using var client = new TcpClient();
        await client.ConnectAsync(endpoint.Host, endpoint.Port, cancellationToken).ConfigureAwait(false);
        X509Certificate2[] presented = [];

        // Accept everything so the certificate can be observed; trust is evaluated afterwards.
        using var ssl = new SslStream(client.GetStream(), leaveInnerStreamOpen: false, (_, _, chain, _) =>
        {
            presented = chain?.ChainElements.Select(e => X509CertificateLoader.LoadCertificate(e.Certificate.RawData)).ToArray() ?? [];
            return true;
        });
        await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions { TargetHost = endpoint.Host }, cancellationToken).ConfigureAwait(false);

        X509Certificate? remote = ssl.RemoteCertificate;
        if (remote is null)
        {
            throw new CryptographicException("The endpoint presented no certificate.");
        }

        return (X509CertificateLoader.LoadCertificate(remote.GetRawCertData()), presented);
    }
}
