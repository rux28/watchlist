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
}
