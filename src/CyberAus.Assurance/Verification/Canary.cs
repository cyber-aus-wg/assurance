using System.Text;

namespace CyberAus.Assurance.Verification;

/// <summary>
/// A unique synthetic marker used to recognise disclosure of supplied content.
/// </summary>
/// <remarks>
/// Presence testing operates only on content supplied by the caller. A canary
/// cannot establish that a record was processed or that collection succeeded;
/// the consuming test must verify both separately before treating absence as
/// evidence of protection. Instances are immutable once created.
/// </remarks>
public sealed class Canary
{
    /// <summary>
    /// The default prefix used by <see cref="Create()"/>.
    /// </summary>
    public const string DefaultPrefix = "CYBERAUS-CANARY";

    /// <summary>
    /// Gets the identity of the synthetic marker.
    /// </summary>
    public Guid Id { get; }

    /// <summary>
    /// Gets the synthetic value supplied to the system under test.
    /// </summary>
    public string Value { get; }

    private Canary(string prefix)
    {
        Id = Guid.NewGuid();
        Value = prefix + "-" + Id.ToString("N");
    }

    /// <summary>
    /// Creates a canary using the default prefix <c>CYBERAUS-CANARY</c>.
    /// </summary>
    /// <returns>A new canary with a unique identity.</returns>
    public static Canary Create() => new(DefaultPrefix);

    /// <summary>
    /// Creates a canary using the supplied prefix.
    /// </summary>
    /// <param name="prefix">Prefix preserved verbatim at the start of <see cref="Value"/>.</param>
    /// <returns>A new canary with a unique identity.</returns>
    /// <exception cref="ArgumentException">The prefix is null, empty or whitespace.</exception>
    public static Canary Create(string prefix)
    {
        if (string.IsNullOrWhiteSpace(prefix))
        {
            throw new ArgumentException("The prefix must not be null, empty or whitespace.", nameof(prefix));
        }

        return new Canary(prefix);
    }

    /// <summary>
    /// Reports whether the marker value occurs in the supplied text.
    /// </summary>
    /// <param name="content">Text to search, using ordinal comparison.</param>
    /// <returns><see langword="true"/> when the value occurs in <paramref name="content"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="content"/> is null.</exception>
    public bool IsPresentIn(string content)
    {
        ArgumentNullException.ThrowIfNull(content);
        return content.Contains(Value, StringComparison.Ordinal);
    }

    /// <summary>
    /// Reports whether the UTF-8 byte encoding of the marker value occurs in the supplied bytes.
    /// </summary>
    /// <param name="content">Bytes to search as an ordinal byte subsequence.</param>
    /// <returns><see langword="true"/> when the encoded value occurs in <paramref name="content"/>.</returns>
    public bool IsPresentIn(ReadOnlyMemory<byte> content)
    {
        ReadOnlySpan<byte> needle = Encoding.UTF8.GetBytes(Value);
        ReadOnlySpan<byte> haystack = content.Span;
        if (needle.Length == 0 || haystack.Length < needle.Length)
        {
            return false;
        }

        for (int start = 0; start <= haystack.Length - needle.Length; start++)
        {
            if (haystack.Slice(start, needle.Length).SequenceEqual(needle))
            {
                return true;
            }
        }

        return false;
    }
}
