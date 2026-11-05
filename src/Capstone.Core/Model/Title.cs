using SharpQuest.Contracts;

namespace Capstone.Core.Model;

/// <summary>
/// One thing on the watchlist. Abstract: nobody watches "a title", they watch a <see cref="Movie"/> or a
/// <see cref="Series"/>. What every title shares lives here; how it describes itself is up to each kind.
/// </summary>
public abstract class Title : IItem, IDescribable
{
    // Validation in the setter needs a backing field: the property checks, the field stores.
    private readonly string _id = "";
    private readonly string _name = "";
    private readonly int _year;
    private readonly IReadOnlyList<string> _genres = [];
    private readonly int? _runtimeMinutes;
    private double? _rating;

    public required string Id
    {
        get => _id;
        init => _id = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A title needs an Id.", nameof(Id))
            : value;
    }

    public required string Name
    {
        get => _name;
        init => _name = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A title needs a name.", nameof(Name))
            : value.Trim();
    }

    public required int Year
    {
        get => _year;
        init => _year = value is >= 1888 and <= 2100
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Year), value, "Release year is between 1888 and 2100.");
    }

    /// <summary>Trimmed, no blanks, no duplicates. Empty means "no genres recorded".</summary>
    public IReadOnlyList<string> Genres
    {
        get => _genres;
        init => _genres = value
            .Where(g => !string.IsNullOrWhiteSpace(g))
            .Select(g => g.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    /// <summary>A film's length, or one episode's length for a series. Null means "not known".</summary>
    public int? RuntimeMinutes
    {
        get => _runtimeMinutes;
        init => _runtimeMinutes = value is null or > 0
            ? value
            : throw new ArgumentOutOfRangeException(nameof(RuntimeMinutes), value, "Runtime is positive.");
    }

    public Status Status { get; set; } = Status.Planned;

    /// <summary>Null means "not rated", which is not the same as a zero.</summary>
    public double? Rating
    {
        get => _rating;
        set => _rating = value is null or (>= 0 and <= 10)
            ? value
            : throw new ArgumentOutOfRangeException(nameof(Rating), value, "Rating is between 0 and 10.");
    }

    public Franchise? Franchise { get; private set; }

    public string DisplayName => $"{Name} ({Year})";

    /// <summary>
    /// Minutes still to watch. A finished or dropped title costs nothing more, however long it is.
    /// Null means "nobody knows": no runtime on record, or a series still airing. That is not the same as zero.
    /// </summary>
    public int? MinutesLeft => Status is Status.Finished or Status.Dropped ? 0 : MinutesToFinish;

    /// <summary>What finishing this title would take. Each kind knows its own arithmetic.</summary>
    protected abstract int? MinutesToFinish { get; }

    /// <summary>Moves this title into a franchise, or out of every franchise with null.</summary>
    public void JoinFranchise(Franchise? franchise)
    {
        Franchise?.Detach(this);
        Franchise = franchise;
        franchise?.Attach(this);
    }

    /// <summary>
    /// One line about this title. Abstract: a film talks about its runtime, a series about its episodes,
    /// and whoever calls it through a <see cref="Title"/> doesn't need to know which one it holds.
    /// </summary>
    public abstract string Describe();

    /// <summary>The line every kind shares, with <paramref name="kindPart"/> being the part only that kind knows.</summary>
    protected string DescribeWith(string kindPart)
    {
        var genres = Genres.Count == 0 ? "" : $" · {string.Join("/", Genres)}";
        var rating = Rating is { } r ? $" · {r:0.#}/10" : " · not rated";
        var franchise = Franchise is null ? "" : $" · {Franchise.Name}";
        return $"[{Id}] {DisplayName} · {kindPart} · {Status}{genres}{rating}{franchise}";
    }

    public override string ToString() => Describe();
}