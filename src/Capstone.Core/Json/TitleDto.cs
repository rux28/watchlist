using Capstone.Core.Model;

namespace Capstone.Core.Json;

/// <summary>
/// The shape of a title on disk. Everything is nullable on purpose: JSON from outside
/// can be missing anything, and the mapper decides what is acceptable.
/// A franchise is stored by name; the mapper turns names back into shared Franchise objects.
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
    string? Franchise);
