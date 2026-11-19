using System.Text.Json;
using System.Text.Json.Serialization;
using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Json;

public sealed class TitleMapper : IItemMapper
{
    // Shared with WatchlistFile, so one title written alone and a whole list written at once look the same.
    internal static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    // Titles that name the same franchise get the same Franchise object, not one copy each.
    private readonly Dictionary<string, Franchise> _franchises = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Every franchise met so far while reading titles.</summary>
    public IReadOnlyCollection<Franchise> Franchises => _franchises.Values;

    public string ToJson(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);
        if (item is not Title t)
            throw new ArgumentException($"This mapper only knows titles, not {item.GetType().Name}.", nameof(item));

        return JsonSerializer.Serialize(ToDto(t), Options);
    }

    public IItem? FromJson(string json)
    {
        TitleDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<TitleDto>(json, Options);
        }
        catch (JsonException)
        {
            return null; // not JSON, or not an object, or a value of the wrong type
        }

        return dto is null ? null : FromDto(dto);
    }

    // On disk every row says which kind it is. Progress alone would do for two kinds, but a third kind
    // (Anime, Documentary) would have nothing to tell it apart, and guessing is how a series comes back a film.
    public static TitleDto ToDto(Title t)
    {
        ArgumentNullException.ThrowIfNull(t);
        var progress = (t as Series)?.Progress;
        return new(t.Id, t.Name, t.Year, [.. t.Genres], t.RuntimeMinutes, t.Status, t.Rating,
            progress?.Seen, progress?.Total, t.Franchise?.Name, KindOf(t), t.Franchise?.Studio);
    }

    private static string KindOf(Title t) => t switch
    {
        Movie => nameof(Movie),
        Series => nameof(Series),
        _ => throw new ArgumentException($"No row shape for a {t.GetType().Name} yet.", nameof(t)),
    };

    /// <summary>Null when the DTO is missing something a title cannot exist without.</summary>
    public Title? FromDto(TitleDto dto)
    {
        ArgumentNullException.ThrowIfNull(dto);
        if (string.IsNullOrWhiteSpace(dto.Id)) return null;
        if (string.IsNullOrWhiteSpace(dto.Name)) return null;
        if (dto.Year is not { } year || year is < 1888 or > 2100) return null;
        if (dto.RuntimeMinutes is <= 0) return null;
        if (dto.Rating is < 0 or > 10) return null;
        if (dto.Status is { } status && !Enum.IsDefined(status)) return null; // "status": 42 is not a status

        // No kind written down (a hand-edited seed file): episodes seen means a series, nothing means a film.
        var kind = dto.Kind?.Trim() ?? (dto.EpisodesSeen is null ? nameof(Movie) : nameof(Series));

        Title title;
        if (kind.Equals(nameof(Movie), StringComparison.OrdinalIgnoreCase))
        {
            // A film with an episode count is a mistake, not a film.
            if (dto.EpisodesSeen is not null || dto.EpisodesTotal is not null) return null;
            title = new Movie
            {
                Id = dto.Id, Name = dto.Name, Year = year, Genres = dto.Genres ?? [],
                RuntimeMinutes = dto.RuntimeMinutes, Status = dto.Status ?? Status.Planned, Rating = dto.Rating,
            };
        }
        else if (kind.Equals(nameof(Series), StringComparison.OrdinalIgnoreCase))
        {
            // Every series has progress; a total without episodes seen is half a record.
            if (dto.EpisodesSeen is not { } seen) return null;
            if (seen < 0 || dto.EpisodesTotal is < 1 || seen > dto.EpisodesTotal) return null;
            title = new Series
            {
                Id = dto.Id, Name = dto.Name, Year = year, Genres = dto.Genres ?? [],
                RuntimeMinutes = dto.RuntimeMinutes, Status = dto.Status ?? Status.Planned, Rating = dto.Rating,
                Progress = new Progress(seen, dto.EpisodesTotal),
            };
        }
        else
        {
            return null; // a kind we don't know
        }

        if (!string.IsNullOrWhiteSpace(dto.Franchise))
            title.JoinFranchise(FranchiseNamed(dto.Franchise, dto.FranchiseStudio));

        return title;
    }

    private Franchise FranchiseNamed(string name, string? studio)
    {
        name = name.Trim();
        if (!_franchises.TryGetValue(name, out var franchise))
        {
            franchise = new Franchise { Name = name };
            _franchises.Add(name, franchise);
        }

        // The first row that knows the studio fills it in; the setter turns blanks into null.
        franchise.Studio ??= studio;
        return franchise;
    }
}
