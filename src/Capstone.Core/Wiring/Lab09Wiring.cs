using Capstone.Core.Storage;
using Capstone.Core.ViewModels;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab09Wiring : ILab09Wiring
{
    private readonly Lab02Wiring _lab02 = new();

    public IItemStore CreateStore() => new Watchlist();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);

    // A new view model each call: two windows over two stores share nothing.
    public ICatalogueViewModel CreateViewModel(IItemStore store) =>
        new WatchlistViewModel(Lab05Wiring.AsWatchlist(store));
}
