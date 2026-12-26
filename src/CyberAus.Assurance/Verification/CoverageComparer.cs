namespace CyberAus.Assurance.Verification;

/// <summary>
/// Compares expected and observed collections using caller-selected identity semantics.
/// </summary>
/// <remarks>
/// Inputs are materialised once. The same equality semantics govern missing,
/// unexpected and duplicate detection: an entry is missing when no unmatched
/// observed entry equals it, unexpected when no unmatched expected entry
/// equals it, and a duplicate when an identity occurs beyond its first
/// occurrence on a side. Duplicates list expected-side extras first, then
/// observed-side extras, in encounter order.
/// </remarks>
public static class CoverageComparer
{
    /// <summary>
    /// Compares expected and observed collections and reports their differences.
    /// </summary>
    /// <typeparam name="T">The type of items being compared.</typeparam>
    /// <param name="expected">Items the test expected to observe.</param>
    /// <param name="observed">Items actually supplied for comparison.</param>
    /// <param name="comparer">Equality used for all differences; the default comparer when null.</param>
    /// <returns>A comparison describing missing, unexpected and duplicate entries.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="expected"/> or <paramref name="observed"/> is null.</exception>
    public static CoverageComparison<T> Compare<T>(
        IEnumerable<T> expected,
        IEnumerable<T> observed,
        IEqualityComparer<T>? comparer = null)
    {
        ArgumentNullException.ThrowIfNull(expected);
        ArgumentNullException.ThrowIfNull(observed);

        IEqualityComparer<T> equality = comparer ?? EqualityComparer<T>.Default;
        T[] expectedItems = expected.ToArray();
        T[] observedItems = observed.ToArray();

        List<T> missing = FindUnmatched(expectedItems, observedItems, equality);
        List<T> unexpected = FindUnmatched(observedItems, expectedItems, equality);
        List<T> duplicates = FindExtras(expectedItems, equality);
        duplicates.AddRange(FindExtras(observedItems, equality));

        bool isComplete = missing.Count == 0 && unexpected.Count == 0 && duplicates.Count == 0;
        return new CoverageComparison<T>(expectedItems, observedItems, missing, unexpected, duplicates, isComplete);
    }

    /// <summary>
    /// Finds distinct source identities absent from <paramref name="target"/>.
    /// Multiplicity is reported separately through duplicates, so each
    /// absent identity is listed once, at its first occurrence.
    /// </summary>
    /// <param name="source">Items examined in input order.</param>
    /// <param name="target">Items available for matching.</param>
    /// <param name="equality">Equality used for matching.</param>
    /// <returns>Absent identities, in first-occurrence input order.</returns>
    private static List<T> FindUnmatched<T>(T[] source, T[] target, IEqualityComparer<T> equality)
    {
        var absent = new List<T>();
        foreach (T item in source)
        {
            bool present = target.Any(targetItem => equality.Equals(item, targetItem));
            bool alreadyReported = absent.Any(reported => equality.Equals(item, reported));
            if (!present && !alreadyReported)
            {
                absent.Add(item);
            }
        }

        return absent;
    }

    /// <summary>
    /// Finds occurrences beyond the first for each identity, in encounter order.
    /// </summary>
    /// <param name="items">Items examined in input order.</param>
    /// <param name="equality">Equality used for identity.</param>
    /// <returns>Extra occurrences beyond the first of each identity.</returns>
    private static List<T> FindExtras<T>(T[] items, IEqualityComparer<T> equality)
    {
        var seen = new List<T>();
        var extras = new List<T>();
        foreach (T item in items)
        {
            if (seen.Any(seenItem => equality.Equals(item, seenItem)))
            {
                extras.Add(item);
            }
            else
            {
                seen.Add(item);
            }
        }

        return extras;
    }
}
