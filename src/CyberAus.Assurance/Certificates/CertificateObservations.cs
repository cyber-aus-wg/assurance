using System.Net.Security;
using System.Security.Cryptography.X509Certificates;

namespace CyberAus.Assurance.Certificates;

/// <summary>
/// The result of validating a certificate against a policy.
/// </summary>
/// <remarks>
/// Each condition is reported independently: trust, expiry, future
/// validity, hostname matching, TLS policy errors and chain status never
/// imply one another.
/// </remarks>
public sealed record CertificateValidation
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificateValidation"/> class.
    /// </summary>
    /// <param name="isTrusted">Trust result under the supplied policy.</param>
    /// <param name="isExpired">Whether the certificate has expired.</param>
    /// <param name="isNotYetValid">Whether the validity period is still in the future.</param>
    /// <param name="matchesHostname">Hostname verification result.</param>
    /// <param name="errors">TLS policy errors observed during validation.</param>
    /// <param name="chainStatus">Individual chain validation observations.</param>
    /// <exception cref="ArgumentNullException"><paramref name="chainStatus"/> is null.</exception>
    public CertificateValidation(
        bool isTrusted,
        bool isExpired,
        bool isNotYetValid,
        bool matchesHostname,
        SslPolicyErrors errors,
        IReadOnlyList<X509ChainStatus> chainStatus)
    {
        ArgumentNullException.ThrowIfNull(chainStatus);
        IsTrusted = isTrusted;
        IsExpired = isExpired;
        IsNotYetValid = isNotYetValid;
        MatchesHostname = matchesHostname;
        Errors = errors;
        ChainStatus = chainStatus.ToArray();
    }

    /// <summary>
    /// Gets the trust result under the supplied policy.
    /// </summary>
    public bool IsTrusted { get; }

    /// <summary>
    /// Gets whether the certificate has expired.
    /// </summary>
    public bool IsExpired { get; }

    /// <summary>
    /// Gets whether the validity period is still in the future.
    /// </summary>
    public bool IsNotYetValid { get; }

    /// <summary>
    /// Gets the hostname verification result.
    /// </summary>
    public bool MatchesHostname { get; }

    /// <summary>
    /// Gets the TLS policy errors observed during validation.
    /// </summary>
    public SslPolicyErrors Errors { get; }

    /// <summary>
    /// Gets the individual chain validation observations.
    /// </summary>
    public IReadOnlyList<X509ChainStatus> ChainStatus { get; }

    /// <summary>
    /// Determines whether another validation has the same observed values.
    /// </summary>
    /// <param name="other">Validation to compare.</param>
    /// <returns><see langword="true"/> when all values, including chain statuses, are equal.</returns>
    public bool Equals(CertificateValidation? other)
        => other is not null
           && IsTrusted == other.IsTrusted
           && IsExpired == other.IsExpired
           && IsNotYetValid == other.IsNotYetValid
           && MatchesHostname == other.MatchesHostname
           && Errors == other.Errors
           && ChainStatus.SequenceEqual(other.ChainStatus);

    /// <summary>
    /// Returns a hash code consistent with value equality.
    /// </summary>
    /// <returns>A hash code for this validation.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(IsTrusted);
        hash.Add(IsExpired);
        hash.Add(IsNotYetValid);
        hash.Add(MatchesHostname);
        hash.Add(Errors);
        foreach (X509ChainStatus status in ChainStatus)
        {
            hash.Add(status);
        }

        return hash.ToHashCode();
    }
}

/// <summary>
/// Policy for certificate validation.
/// </summary>
public sealed record CertificatePolicy
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CertificatePolicy"/> class.
    /// </summary>
    /// <param name="hostname">Expected host name, when one is required.</param>
    /// <param name="trustedRoots">Trust anchors; empty means the system trust store.</param>
    /// <exception cref="ArgumentNullException"><paramref name="trustedRoots"/> is null.</exception>
    public CertificatePolicy(string? hostname, IReadOnlyList<X509Certificate2> trustedRoots)
    {
        ArgumentNullException.ThrowIfNull(trustedRoots);
        Hostname = hostname;
        TrustedRoots = trustedRoots.ToArray();
    }

    /// <summary>
    /// Gets the expected host name, when one is required.
    /// </summary>
    public string? Hostname { get; }

    /// <summary>
    /// Gets the trust anchors; empty means the system trust store.
    /// </summary>
    public IReadOnlyList<X509Certificate2> TrustedRoots { get; }

    /// <summary>
    /// Determines whether another policy has the same requirements.
    /// </summary>
    /// <param name="other">Policy to compare.</param>
    /// <returns><see langword="true"/> when the hostname and trust anchors are equal.</returns>
    public bool Equals(CertificatePolicy? other)
        => other is not null
           && Hostname == other.Hostname
           && TrustedRoots.SequenceEqual(other.TrustedRoots);

    /// <summary>
    /// Returns a hash code consistent with value equality.
    /// </summary>
    /// <returns>A hash code for this policy.</returns>
    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(Hostname);
        foreach (X509Certificate2 root in TrustedRoots)
        {
            hash.Add(root);
        }

        return hash.ToHashCode();
    }
}
