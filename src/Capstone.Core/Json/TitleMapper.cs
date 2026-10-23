using System.Text.Json;
using System.Text.Json.Serialization;
using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Json;

public sealed class TitleMapper : IItemMapper
{
    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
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

    // On disk the kind is implied: a series has episodes, a film doesn't.
    public static TitleDto ToDto(Title t)
    {
        var progress = (t as Series)?.Progress;
        return new(t.Id, t.Name, t.Year, [.. t.Genres], t.RuntimeMinutes, t.Status, t.Rating,
            progress?.Seen, progress?.Total, t.Franchise?.Name);
    }

    /// <summary>Null when the DTO is missing something a title cannot exist without.</summary>
    public Title? FromDto(TitleDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Id)) return null;
        if (string.IsNullOrWhiteSpace(dto.Name)) return null;
        if (dto.Year is not { } year || year is < 1888 or > 2100) return null;
        if (dto.RuntimeMinutes is <= 0) return null;
        if (dto.Rating is < 0 or > 10) return null;

        // A series has episodes seen; a total without it would be a film with an episode count.
        Progress? progress = null;
        if (dto.EpisodesSeen is { } seen)
        {
            if (seen < 0 || dto.EpisodesTotal is < 1 || seen > dto.EpisodesTotal) return null;
            progress = new Progress(seen, dto.EpisodesTotal);
        }
        else if (dto.EpisodesTotal is not null)
        {
            return null;
        }

        Title title = progress is null
            ? new Movie
            {
                Id = dto.Id, Name = dto.Name, Year = year, Genres = dto.Genres ?? [],
                RuntimeMinutes = dto.RuntimeMinutes, Status = dto.Status ?? Status.Planned, Rating = dto.Rating,
            }
            : new Series
            {
                Id = dto.Id, Name = dto.Name, Year = year, Genres = dto.Genres ?? [],
                RuntimeMinutes = dto.RuntimeMinutes, Status = dto.Status ?? Status.Planned, Rating = dto.Rating,
                Progress = progress,
            };

        if (!string.IsNullOrWhiteSpace(dto.Franchise))
            title.JoinFranchise(FranchiseNamed(dto.Franchise));

        return title;
    }

    private Franchise FranchiseNamed(string name)
    {
        name = name.Trim();
        if (!_franchises.TryGetValue(name, out var franchise))
        {
            franchise = new Franchise { Name = name };
            _franchises.Add(name, franchise);
        }

        return franchise;
    }
}