using System.Diagnostics.CodeAnalysis;
using SharpQuest.Contracts;

namespace Capstone.Core.Storage;

/// <summary>Lookups and batch adds that work on any store, not just the <see cref="Watchlist"/>.</summary>
public static class ItemStoreExtensions
{
    /// <summary>
    /// The first item whose DisplayName is exactly <paramref name="name"/>. A Try method: a missing or blank
    /// name is "not found", never an exception, and <paramref name="found"/> is null whenever the answer is false.
    /// </summary>
    public static bool TryFindByName(this IItemStore store, string? name, [NotNullWhen(true)] out IItem? found)
    {
        ArgumentNullException.ThrowIfNull(store);

        found = string.IsNullOrWhiteSpace(name)
            ? null
            : store.All().FirstOrDefault(item => string.Equals(item.DisplayName, name, StringComparison.Ordinal));
        return found is not null;
    }

    /// <summary>
    /// Adds every item in order and returns how many. The store's own rules still apply, one item at a time:
    /// a null or a duplicate throws, and whatever came before it stays added.
    /// </summary>
    public static int AddAll(this IItemStore store, params IItem[] items)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(items);

        foreach (var item in items)
            store.Add(item);

        return items.Length;
    }

    /// <summary>
    /// The items <paramref name="keep"/> says yes to, in store order. It is asked once per item, right now.
    /// Not called Where: a Watchlist is enumerable, so this would silently beat LINQ's lazy Where.
    /// </summary>
    public static IReadOnlyList<IItem> Keep(this IItemStore store, Func<IItem, bool> keep)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(keep);

        var kept = new List<IItem>();
        foreach (var item in store.All())
        {
            if (keep(item))
                kept.Add(item);
        }

        return kept;
    }

    /// <summary>One string per item, in store order, each made by <paramref name="describe"/>.</summary>
    public static IReadOnlyList<string> Map(this IItemStore store, Func<IItem, string> describe)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(describe);

        var described = new List<string>(store.Count);
        foreach (var item in store.All())
            described.Add(describe(item));

        return described;
    }

    /// <summary>
    /// Runs <paramref name="action"/> on every item, in store order. It walks the snapshot All() returns,
    /// so an action that adds to or removes from the store doesn't disturb the walk.
    /// </summary>
    public static void ForEach(this IItemStore store, Action<IItem> action)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentNullException.ThrowIfNull(action);

        foreach (var item in store.All())
            action(item);
    }
}
