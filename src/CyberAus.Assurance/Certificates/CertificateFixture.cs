using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace CyberAus.Assurance.Certificates;

/// <summary>
/// Creates and disposes of isolated certificate material for tests.
/// </summary>
/// <remarks>
/// The fixture owns every <see cref="X509Certificate2"/> it returns, including
/// private keys; callers must not dispose returned certificates. Create an
/// authority first with <see cref="CreateAuthority"/>; issued certificates
/// chain only against that authority and never against shared trust state.
/// Disposal releases every owned certificate and is idempotent; creation
/// after disposal throws <see cref="ObjectDisposedException"/>.
/// </remarks>
public sealed class CertificateFixture : IDisposable
{
    private static readonly Oid ServerAuthentication = new("1.3.6.1.5.5.7.3.1");
    private static readonly Oid ClientAuthentication = new("1.3.6.1.5.5.7.3.2");

    private readonly List<X509Certificate2> _created = new();
    private X509Certificate2? _authority;
    private bool _disposed;

    /// <summary>
    /// Creates a self-signed certificate authority.
    /// </summary>
    /// <param name="name">Common name of the authority.</param>
    /// <returns>The authority certificate, owned by this fixture.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty or whitespace.</exception>
    /// <exception cref="InvalidOperationException">An authority has already been created.</exception>
    /// <exception cref="ObjectDisposedException">The fixture has been disposed.</exception>
    public X509Certificate2 CreateAuthority(string name)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("The authority name must not be null, empty or whitespace.", nameof(name));
        }

        if (_authority is not null)
        {
            throw new InvalidOperationException("This fixture already has an authority.");
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        using RSA key = RSA.Create(2048);
        var request = new CertificateRequest($"CN={name}", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        request.CertificateExtensions.Add(new X509BasicConstraintsExtension(
            certificateAuthority: true, hasPathLengthConstraint: false, pathLengthConstraint: 0, critical: true));
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, critical: true));

        X509Certificate2 authority = request.CreateSelfSigned(now.AddDays(-1), now.AddDays(365));
        _authority = authority;
        _created.Add(authority);
        return authority;
    }

    /// <summary>
    /// Creates a server certificate issued by the fixture authority.
    /// </summary>
    /// <param name="hostname">Host name carried as a DNS subject alternative name.</param>
    /// <param name="lifetime">Validity period after the start of validity.</param>
    /// <returns>The server certificate, owned by this fixture.</returns>
    /// <exception cref="ArgumentException"><paramref name="hostname"/> is null, empty or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime"/> is not positive.</exception>
    /// <exception cref="InvalidOperationException">No authority has been created.</exception>
    /// <exception cref="ObjectDisposedException">The fixture has been disposed.</exception>
    public X509Certificate2 CreateServerCertificate(string hostname, TimeSpan lifetime)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(hostname))
        {
            throw new ArgumentException("The hostname must not be null, empty or whitespace.", nameof(hostname));
        }

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "The lifetime must be positive.");
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        return Issue(
            $"CN={hostname}",
            now.AddDays(-1),
            now + lifetime,
            request =>
            {
                var sanBuilder = new SubjectAlternativeNameBuilder();
                sanBuilder.AddDnsName(hostname);
                request.CertificateExtensions.Add(sanBuilder.Build());
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { ServerAuthentication }, critical: false));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(
                    X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
            });
    }

    /// <summary>
    /// Creates a client certificate issued by the fixture authority.
    /// </summary>
    /// <param name="name">Common name of the client.</param>
    /// <param name="lifetime">Validity period after the start of validity.</param>
    /// <returns>The client certificate, owned by this fixture.</returns>
    /// <exception cref="ArgumentException"><paramref name="name"/> is null, empty or whitespace.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="lifetime"/> is not positive.</exception>
    /// <exception cref="InvalidOperationException">No authority has been created.</exception>
    /// <exception cref="ObjectDisposedException">The fixture has been disposed.</exception>
    public X509Certificate2 CreateClientCertificate(string name, TimeSpan lifetime)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("The client name must not be null, empty or whitespace.", nameof(name));
        }

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "The lifetime must be positive.");
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        return Issue(
            $"CN={name}",
            now.AddDays(-1),
            now + lifetime,
            request =>
            {
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { ClientAuthentication }, critical: false));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(
                    X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
            });
    }

    /// <summary>
    /// Creates an expired server certificate issued by the fixture authority.
    /// </summary>
    /// <param name="hostname">Host name carried as a DNS subject alternative name.</param>
    /// <returns>The expired certificate, owned by this fixture.</returns>
    /// <exception cref="ArgumentException"><paramref name="hostname"/> is null, empty or whitespace.</exception>
    /// <exception cref="InvalidOperationException">No authority has been created.</exception>
    /// <exception cref="ObjectDisposedException">The fixture has been disposed.</exception>
    public X509Certificate2 CreateExpiredCertificate(string hostname)
    {
        ThrowIfDisposed();
        if (string.IsNullOrWhiteSpace(hostname))
        {
            throw new ArgumentException("The hostname must not be null, empty or whitespace.", nameof(hostname));
        }

        DateTimeOffset now = DateTimeOffset.UtcNow;
        // The validity window cannot start before the issuer's own NotBefore,
        // so expired material starts at the authority's earliest legal instant
        // and ends about one day in the past. Validity is stored at second
        // granularity, so keep a clear gap between start and end.
        DateTimeOffset notBefore = _authority!.NotBefore;
        // Two seconds past the nominal end keeps the stored (whole-second)
        // values ordered even when both fall in the same second.
        DateTimeOffset notAfter = now.AddDays(-1).AddSeconds(2);

        return Issue(
            $"CN={hostname}",
            notBefore,
            notAfter,
            request =>
            {
                var sanBuilder = new SubjectAlternativeNameBuilder();
                sanBuilder.AddDnsName(hostname);
                request.CertificateExtensions.Add(sanBuilder.Build());
                request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection { ServerAuthentication }, critical: false));
                request.CertificateExtensions.Add(new X509KeyUsageExtension(
                    X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
            });
    }

    /// <summary>
    /// Disposes every certificate created by this fixture.
    /// </summary>
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        foreach (X509Certificate2 certificate in _created)
        {
            certificate.Dispose();
        }

        _created.Clear();
        _authority = null;
    }

    private X509Certificate2 Issue(string subject, DateTimeOffset notBefore, DateTimeOffset notAfter, Action<CertificateRequest> configure)
    {
        if (_authority is null)
        {
            throw new InvalidOperationException("Create an authority before issuing certificates.");
        }

        using RSA key = RSA.Create(2048);
        var request = new CertificateRequest(subject, key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        configure(request);

        byte[] serial = RandomNumberGenerator.GetBytes(16);
        serial[0] &= 0x7F; // Keep the serial positive.

        // Create returns the certificate without the private key; copy it in
        // before the key is disposed.
        X509Certificate2 issued = request.Create(_authority, notBefore, notAfter, serial).CopyWithPrivateKey(key);
        _created.Add(issued);
        return issued;
    }

    private void ThrowIfDisposed()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
    }
}
