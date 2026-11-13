using Capstone.Core.Queries;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab07Wiring : ILab07Wiring
{
    private readonly Lab02Wiring _lab02 = new();

    public IItemStore CreateStore() => new Watchlist();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);

    // Over the Watchlist itself, not All(): All() copies, and a query over a copy can't see later changes.
    // Select only writes the question down; each foreach asks it again, from the start.
    public IEnumerable<string> Names(IItemStore store) =>
        Lab05Wiring.AsWatchlist(store).Select(item => item.DisplayName);

    public IReadOnlyList<IItem> Sorted(IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        // OrderBy builds a new sequence; the caller's list is never touched (List.Sort would rearrange it).
        return items
            .OrderBy(item => item.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(item => item.Id, StringComparer.Ordinal)
            .ToList();
    }

    public IReadOnlyList<IItem> Page(IEnumerable<IItem> items, int skip, int take)
    {
        ArgumentNullException.ThrowIfNull(items);
        // Skip(-1) and Take(-1) quietly do nothing, so a negative page has to be refused here.
        ArgumentOutOfRangeException.ThrowIfNegative(skip);
        ArgumentOutOfRangeException.ThrowIfNegative(take);

        // Order first, then skip: skipping first would page through arrival order instead.
        return Sorted(items).Skip(skip).Take(take).ToList();
    }

    public IReadOnlyList<IItem> Longest(IEnumerable<IItem> items, int n) => items.Longest(n).ToList();

    public Type ExtensionHost => typeof(ItemQueries);

    public StoreStats Summary(IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        // Read once: the sequence might be a query that does real work, or one that can only be read once.
        var list = items.ToList();

        // Average and Longest(1).First() throw on nothing, so nothing gets an answer of its own.
        if (list.Count == 0)
            return new StoreStats(0, 0, null, 0);

        return new StoreStats(
            Count: list.Count,
            DistinctInitials: list
                .Where(item => item.DisplayName.Length > 0)
                .Select(item => char.ToUpperInvariant(item.DisplayName[0]))
                .Distinct()
                .Count(),
            LongestName: list.Longest(1).First().DisplayName,
            AverageNameLength: list.Average(item => item.DisplayName.Length));
    }
}
