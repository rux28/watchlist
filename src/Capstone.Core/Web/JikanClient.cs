using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Capstone.Core.Model;

namespace Capstone.Core.Web;

/// <summary>
/// Reads anime from https://jikan.moe (no key needed, but only a few requests a second: fetch once, save).
/// The HttpClient is passed in, never created here: one HttpClient for the whole program, not one per call.
/// </summary>
public sealed partial class JikanClient(HttpClient http)
{
    private static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    /// <summary>The anime with this MyAnimeList id, or null if Jikan has never heard of it.</summary>
    public async Task<Title?> GetAnimeAsync(int malId, CancellationToken cancellationToken = default)
    {
        using var response = await http.GetAsync($"anime/{malId}", cancellationToken);

        if (response.StatusCode == HttpStatusCode.NotFound)
            return null;

        response.EnsureSuccessStatusCode(); // anything else unexpected is an exception, not a null

        var body = await response.Content.ReadFromJsonAsync<ApiResponse>(Options, cancellationToken);
        if (body?.Data is not { } anime || string.IsNullOrWhiteSpace(anime.Title))
            return null;

        var year = anime.Year ?? anime.Aired?.Prop?.From?.Year;
        if (year is not { } releaseYear)
            return null;

        var id = $"mal-{anime.MalId}";
        var name = anime.TitleEnglish ?? anime.Title;
        var genres = anime.Genres?.Select(g => g.Name).ToList() ?? [];
        var runtime = ParseMinutes(anime.Duration);

        if (anime.Type == "Movie")
            return new Movie { Id = id, Name = name, Year = releaseYear, Genres = genres, RuntimeMinutes = runtime };

        return new Series
        {
            Id = id, Name = name, Year = releaseYear, Genres = genres, RuntimeMinutes = runtime,
            // Jikan says null episodes while a show is still airing: progress with an unknown total.
            Progress = new Progress(0, anime.Episodes is > 0 ? anime.Episodes : null),
        };
    }

    /// <summary>"24 min per ep" → 24, "1 hr 30 min" → 90, anything unreadable → null.</summary>
    private static int? ParseMinutes(string? duration)
    {
        if (duration is null) return null;
        var match = DurationPattern().Match(duration);
        if (!match.Success) return null;

        var hours = match.Groups["h"].Success ? int.Parse(match.Groups["h"].Value) : 0;
        var minutes = match.Groups["m"].Success ? int.Parse(match.Groups["m"].Value) : 0;
        var total = hours * 60 + minutes;
        return total > 0 ? total : null;
    }

    [GeneratedRegex(@"(?:(?<h>\d+)\s*hr)?\s*(?:(?<m>\d+)\s*min)?")]
    private static partial Regex DurationPattern();

    // Only the parts of Jikan's response we use. Everything else is ignored by the deserializer.
    private sealed record ApiResponse(ApiAnime? Data);

    private sealed record ApiAnime(
        int MalId,
        string? Title,
        string? TitleEnglish,
        string? Type,
        int? Episodes,
        string? Duration,
        int? Year,
        ApiAired? Aired,
        List<ApiNamed>? Genres);

    private sealed record ApiAired(ApiAiredProp? Prop);

    private sealed record ApiAiredProp(ApiDate? From);

    private sealed record ApiDate(int? Year);

    private sealed record ApiNamed(string Name);
}
