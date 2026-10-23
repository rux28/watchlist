using Capstone.Core.Model;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab04Wiring : ILab04Wiring
{
    private static readonly (string Name, int Year, int Minutes)[] Movies =
    [
        ("Spirited Away", 2001, 125),
        ("The Return of the King", 2003, 201),
        ("Iron Man", 2008, 126),
        ("Princess Mononoke", 1997, 134),
    ];

    private static readonly (string Name, int Year, int Episodes)[] Shows =
    [
        ("Breaking Bad", 2008, 62),
        ("Andor", 2022, 24),
        ("Loki", 2021, 12),
        ("Fullmetal Alchemist: Brotherhood", 2009, 64),
    ];

    public IItemStore CreateStore() => new Watchlist();

    public Type BaseType => typeof(Title);

    public IReadOnlyList<Type> KindTypes { get; } = [typeof(Movie), typeof(Series)];

    public IItem CreateOfKind(int kindIndex, int seed)
    {
        switch (kindIndex)
        {
            case 0:
            {
                var (name, year, minutes) = Movies[Math.Abs(seed) % Movies.Length];
                return new Movie { Id = $"mv-{seed:D4}", Name = name, Year = year, RuntimeMinutes = minutes };
            }
            case 1:
            {
                var (name, year, episodes) = Shows[Math.Abs(seed) % Shows.Length];
                return new Series { Id = $"tv-{seed:D4}", Name = name, Year = year, Progress = new Progress(0, episodes) };
            }
            default:
                throw new ArgumentOutOfRangeException(nameof(kindIndex), kindIndex, "Kind 0 is a movie, kind 1 a series.");
        }
    }

    public string Describe(IItem item) => item is Title title ? title.Describe() : item.DisplayName;

    public IReadOnlyList<string> DescribeAll(IItemStore store)
    {
        var lines = new List<string>(store.Count);
        foreach (var item in store.All())
            lines.Add(Describe(item));
        return lines;
    }

    public string Classify(IItem item) => TitleLabels.Kind(item);

    public bool TryFindByName(IItemStore store, string name, out IItem? found) => store.TryFindByName(name, out found);

    public int AddAll(IItemStore store, params IItem[] items) => store.AddAll(items);
}
