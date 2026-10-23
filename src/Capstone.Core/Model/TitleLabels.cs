using SharpQuest.Contracts;

namespace Capstone.Core.Model;

/// <summary>
/// The outside world sorting titles into categories. <see cref="Title.Describe"/> is a title speaking for itself;
/// these are switch expressions that look at what a title is, and decide.
/// </summary>
public static class TitleLabels
{
    /// <summary>What kind of thing this is. Anything that isn't one of our kinds still gets an answer.</summary>
    public static string Kind(IItem item) => item switch
    {
        null => throw new ArgumentNullException(nameof(item)),
        Movie => "Film",
        Series => "Series",
        _ => "Not a title",
    };

    /// <summary>A hint for planning the evening: a series two episodes from the end is "almost done".</summary>
    public static string Hint(Title title) => title switch
    {
        null => throw new ArgumentNullException(nameof(title)),
        { Status: Status.Finished } => "done",
        { Status: Status.Dropped } => "dropped",
        Series { Progress.Total: null } => "still airing",
        Series { Progress.Left: <= 2 } => "almost done",
        Series { Progress.Left: { } left } => $"{left} episodes to go",
        Movie { RuntimeMinutes: > 180 } => "block an evening",
        Movie { RuntimeMinutes: <= 100 } => "a quick one",
        Movie => "one evening",
        _ => "",
    };
}
