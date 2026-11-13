using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Queries;

/// <summary>Average rating of one franchise, and how many rated titles it is the average of.</summary>
public sealed record FranchiseRating(string Franchise, double AverageRating, int RatedTitles);

/// <summary>
/// The questions a streaming app won't answer, asked of my own list. Each is one LINQ chain over the
/// items; OfType&lt;Title&gt; skips anything in the sequence that isn't a title instead of failing on it.
/// </summary>
public static class WatchlistQuestions
{
    /// <summary>
    /// Hours still to watch on the whole list. Finished and dropped titles cost nothing; titles of unknown
    /// length (no runtime, or a series still airing) are left out, because Sum skips nulls.
    /// </summary>
    public static double HoursLeft(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return (items.OfType<Title>().Sum(t => t.MinutesLeft) ?? 0) / 60.0;
    }

    /// <summary>
    /// Titles still to watch whose length nobody knows, so <see cref="HoursLeft"/> can't include them:
    /// a series still airing, or a title with no runtime on record. Hours left is a lower bound when this isn't 0.
    /// </summary>
    public static int UnknownLengthCount(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);
        return items.OfType<Title>().Count(t => t.MinutesLeft is null);
    }

    /// <summary>
    /// How many evenings the hours left take, at <paramref name="hoursPerEvening"/> a night. A part-evening
    /// is still an evening, so this rounds up. Titles of unknown length aren't in it, same as HoursLeft.
    /// </summary>
    public static int EveningsLeft(this IEnumerable<IItem> items, double hoursPerEvening)
    {
        ArgumentNullException.ThrowIfNull(items);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(hoursPerEvening);

        return (int)Math.Ceiling(items.HoursLeft() / hoursPerEvening);
    }

    /// <summary>
    /// The genre that shows up most among dropped titles, or null if nothing was ever dropped.
    /// Ties go to the genre that comes first alphabetically, so the answer doesn't depend on load order.
    /// </summary>
    public static string? MostDroppedGenre(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        return items.OfType<Title>()
            .Where(t => t.Status == Status.Dropped)
            .SelectMany(t => t.Genres)
            .GroupBy(g => g, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.Key)
            .FirstOrDefault();
    }

    /// <summary>
    /// Average rating per franchise, best first. Only rated titles count: an unrated title is not a zero.
    /// Franchises with nothing rated, and titles with no franchise, don't appear.
    /// </summary>
    public static IReadOnlyList<FranchiseRating> AverageRatingByFranchise(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        return items.OfType<Title>()
            .Where(t => t.Franchise is not null && t.Rating is not null)
            .GroupBy(t => t.Franchise!.Name, StringComparer.Ordinal)
            .Select(group => new FranchiseRating(group.Key, group.Average(t => t.Rating!.Value), group.Count()))
            .OrderByDescending(r => r.AverageRating)
            .ThenBy(r => r.Franchise, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    /// <summary>
    /// Series I dropped before seeing half of them. A series still airing has no halfway point, so it never
    /// counts. In name order.
    /// </summary>
    public static IReadOnlyList<Series> DroppedBeforeHalfway(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        return items.OfType<Series>()
            .Where(s => s.Status == Status.Dropped && s.Progress.Total is { } total && s.Progress.Seen * 2 < total)
            .OrderBy(s => s.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(s => s.Id, StringComparer.Ordinal)
            .ToList();
    }

    /// <summary>The longest film I've finished, or null if I haven't finished one of known length. Ties go to the lower Id.</summary>
    public static Movie? LongestFinishedFilm(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        return items.OfType<Movie>()
            .Where(m => m.Status == Status.Finished && m.RuntimeMinutes is not null)
            .OrderByDescending(m => m.RuntimeMinutes)
            .ThenBy(m => m.Id, StringComparer.Ordinal)
            .FirstOrDefault();
    }

    /// <summary>
    /// Stretch: how many titles sit in each status. GroupBy hands back a sequence of sequences — one group
    /// per status, each holding its titles — and Count turns each group into a number. A lookup rather than
    /// a plain GroupBy so every status is listed, even one with nothing in it (a missing key is an empty group).
    /// </summary>
    public static IReadOnlyDictionary<Status, int> CountByStatus(this IEnumerable<IItem> items)
    {
        ArgumentNullException.ThrowIfNull(items);

        var counted = items.OfType<Title>().ToLookup(t => t.Status);
        return Enum.GetValues<Status>().ToDictionary(status => status, status => counted[status].Count());
    }
}
