using Capstone.Core.Models;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab02Wiring : ILab02Wiring
{
    public IItemStore CreateStore() => new TitleStore();
    public IItemMapper CreateMapper() => new TitleMapper();
    public IItem CreateSample(int seed) => new Title(
        $"title-{seed}", 
        $"Display name {seed}",
        $"Franchise {seed}",
        new Progress(),
        Status.Dropped);
}