using Capstone.Core.Model;

namespace Capstone.Core.Json;

/// <summary>
/// The shape of a title on disk. Everything is nullable on purpose: JSON from outside
/// can be missing anything, and the mapper decides what is acceptable.
/// A franchise is stored by name; the mapper turns names back into shared Franchise objects.
/// <para>
/// <see cref="Kind"/> says which kind of title the row is ("Movie" or "Series"). It is always written,
/// so a saved file never has to guess. A hand-written row without it is still read: one with episodes is
/// a series, one without is a film. The last two are optional so older rows and callers keep working.
/// </para>
/// </summary>
public sealed record TitleDto(
    string? Id,
    string? Name,
    int? Year,
    List<string>? Genres,
    int? RuntimeMinutes,
    Status? Status,
    double? Rating,
    int? EpisodesSeen,
    int? EpisodesTotal,
    string? Franchise,
    string? Kind = null,
    string? FranchiseStudio = null);