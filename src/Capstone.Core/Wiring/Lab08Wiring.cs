using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab08Wiring : ILab08Wiring
{
    private readonly Lab02Wiring _lab02 = new();
    private readonly Lab04Wiring _lab04 = new();

    public IItemStore CreateStore() => new Watchlist();

    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);

    public IReadOnlyList<Type> KindTypes => _lab04.KindTypes;

    public IItem CreateOfKind(int kindIndex, int seed) => _lab04.CreateOfKind(kindIndex, seed);

    // async + await rather than handing the Task straight back: the guards then throw inside the
    // returned Task, the same way for every caller, and the stack trace still shows this method.
    public async Task SaveAsync(IItemStore store, string path) => await WatchlistFile.SaveAsync(store, path);

    public async Task<IItemStore> LoadAsync(string path) => await WatchlistFile.LoadAsync(path);
}
