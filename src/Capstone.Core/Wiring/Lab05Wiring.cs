using Capstone.Core.Collections;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab05Wiring : ILab05Wiring
{
    private readonly Lab02Wiring _lab02 = new();

    public IItemStore CreateStore() => new Watchlist();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);

    public Type CollectionType => typeof(Watchlist);

    public Type GenericDefinition => typeof(RecentlySeen<>);

    public IItem At(IItemStore store, int index) => AsWatchlist(store)[index];

    public IItem? ById(IItemStore store, string id) => AsWatchlist(store)[id];

    public IReadOnlyList<IItem> EachInOrder(IItemStore store)
    {
        var items = new List<IItem>(store.Count);
        foreach (var item in AsWatchlist(store))
            items.Add(item);
        return items;
    }

    public IEnumerable<IItem> Matching(IItemStore store, string text) => AsWatchlist(store).Matching(text);

    public IReadOnlyList<T> Recent<T>(int capacity, params T[] pushed)
    {
        var recent = new RecentlySeen<T>(capacity);
        foreach (var value in pushed)
            recent.Push(value);
        return recent.ToList();
    }

    internal static Watchlist AsWatchlist(IItemStore store) =>
        store as Watchlist
        ?? throw new ArgumentException($"Expected a {nameof(Watchlist)}, got {store?.GetType().Name ?? "null"}.",
            nameof(store));
}