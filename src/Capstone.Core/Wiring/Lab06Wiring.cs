using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab06Wiring : ILab06Wiring
{
    private readonly Lab02Wiring _lab02 = new();

    public IItemStore CreateStore() => new Watchlist();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);

    public Type PublisherType => typeof(Watchlist);

    public Action Subscribe(IItemStore store, Action<IItem> handler)
    {
        ArgumentNullException.ThrowIfNull(handler);

        var watchlist = Lab05Wiring.AsWatchlist(store);
        watchlist.ItemAdded += handler;

        // A closure: it remembers this watchlist and this handler long after Subscribe has returned.
        return () => watchlist.ItemAdded -= handler;
    }

    public IReadOnlyList<IItem> Where(IItemStore store, Func<IItem, bool> keep) => store.Keep(keep);

    public IReadOnlyList<string> Map(IItemStore store, Func<IItem, string> describe) => store.Map(describe);

    public void ForEach(IItemStore store, Action<IItem> action) => store.ForEach(action);
}
