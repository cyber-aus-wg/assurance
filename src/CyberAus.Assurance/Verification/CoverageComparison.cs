namespace CyberAus.Assurance.Verification;

/// <summary>
/// Describes expected and observed collections and their differences.
/// </summary>
/// <remarks>
/// This type is a report, not a value: value equality is not defined and
/// consumers assert property-level behaviour. Every collection is defensively
/// copied at construction, so later mutation of a source collection cannot
/// change an instance. <see cref="IsComplete"/> is true exactly when
/// <see cref="Missing"/>, <see cref="Unexpected"/> and <see cref="Duplicates"/>
/// are all empty; a both-empty comparison is complete as a comparison but
/// certifies no assessment, so consumers asserting assessment coverage must
/// separately require a non-empty <see cref="Expected"/>.
/// </remarks>
/// <typeparam name="T">The type of items being compared.</typeparam>
public sealed class CoverageComparison<T>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="CoverageComparison{T}"/> class.
    /// </summary>
    /// <param name="expected">Items the test expected to observe.</param>
    /// <param name="observed">Items actually supplied for comparison.</param>
    /// <param name="missing">Expected items absent from the observations.</param>
    /// <param name="unexpected">Observed items outside the expected set.</param>
    /// <param name="duplicates">Repeated entries identified by the comparison.</param>
    /// <param name="isComplete">Whether the comparison has no differences.</param>
    /// <exception cref="ArgumentNullException">Any collection argument is null.</exception>
    public CoverageComparison(
        IEnumerable<T> expected,
        IEnumerable<T> observed,
        IEnumerable<T> missing,
        IEnumerable<T> unexpected,
        IEnumerable<T> duplicates,
        bool isComplete)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(observed);
        ArgumentNullException.ThrowIfNull(missing);
        ArgumentNullException.ThrowIfNull(unexpected);
        ArgumentNullException.ThrowIfNull(duplicates);

        Expected = expected.ToArray();
        Observed = observed.ToArray();
        Missing = missing.ToArray();
        Unexpected = unexpected.ToArray();
        Duplicates = duplicates.ToArray();
        IsComplete = isComplete;
    }

    /// <summary>
    /// Gets the items the test expected to observe.
    /// </summary>
    public IReadOnlyCollection<T> Expected { get; }

    /// <summary>
    /// Gets the items actually supplied for comparison.
    /// </summary>
    public IReadOnlyCollection<T> Observed { get; }

    /// <summary>
    /// Gets the expected items absent from the observations.
    /// </summary>
    public IReadOnlyCollection<T> Missing { get; }

    /// <summary>
    /// Gets the observed items outside the expected set.
    /// </summary>
    public IReadOnlyCollection<T> Unexpected { get; }

    /// <summary>
    /// Gets the repeated entries identified by the comparison.
    /// </summary>
    public IReadOnlyCollection<T> Duplicates { get; }

    /// <summary>
    /// Gets a value indicating whether the comparison has no differences.
    /// </summary>
    public bool IsComplete { get; }
}
