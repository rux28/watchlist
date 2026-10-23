using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.Wiring;

public sealed class Lab02Wiring : ILab02Wiring
{
    private static readonly (string Name, int Year, string Genre)[] Samples =
    [
        ("Spirited Away", 2001, "Fantasy"),
        ("The Fellowship of the Ring", 2001, "Adventure"),
        ("Breaking Bad", 2008, "Crime"),
        ("Fullmetal Alchemist: Brotherhood", 2009, "Action"),
    ];

    public IItemStore CreateStore() => new Watchlist();

    public IItemMapper CreateMapper() => new TitleMapper();

    public IItem CreateSample(int seed)
    {
        var (name, year, genre) = Samples[Math.Abs(seed) % Samples.Length];
        return new Movie
        {
            Id = $"tt-{seed:D4}",
            Name = name,
            Year = year,
            Genres = [genre],
            Status = Status.Planned,
        };
    }
}