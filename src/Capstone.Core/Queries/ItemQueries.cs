using SharpQuest.Contracts;

namespace Capstone.Core.Queries;

/// <summary>
/// Verbs of my own on any sequence of items. The <c>this</c> on the first parameter is the whole trick:
/// <c>ItemQueries.Longest(items, 3)</c> and <c>items.Longest(3)</c> compile to the same call.
/// </summary>
public static class ItemQueries
{
    /// <summary>
    /// The <paramref name="n"/> items with the longest display names, longest first, ties broken by Id.
    /// Deferred, like the LINQ it is built from, but the arguments are checked now, on the call.
    /// </summary>
    public static IEnumerable<IItem> Longest(this IEnumerable<IItem> items, int n)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegative(n);

        // OrderBy is stable, so without ThenBy equal lengths keep the order they arrived in.
        return items
            .OrderByDescending(i => i.DisplayName.Length)
            .ThenBy(i => i.Id, StringComparer.Ordinal)
            .Take(n);
    }

    /// <summary>Every display name on one line, in the order given: <c>store.OneLine()</c>.</summary>
    public static string OneLine(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return string.Join(", ", items.Select(i => i.DisplayName));
    }

    /// <summary>True when there is nothing in the sequence. Any() stops at the first item; Count() would read them all.</summary>
    public static bool IsEmpty(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return !items.Any();
    }
}
