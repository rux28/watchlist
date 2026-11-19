namespace Capstone.Core.Model;

/// <summary>
/// A series: episodes are numbers inside it (<see cref="Progress"/>), not items of their own.
/// <see cref="Title.RuntimeMinutes"/> is the length of one episode.
/// </summary>
public sealed class Series : Title
{
    /// <summary>Episodes seen and in total. Every series has one; a film never does.</summary>
    public required Progress Progress { get; set; }

    /// <summary>
    /// One more episode seen. Watching starts the series, and the last episode finishes it.
    /// A finished series has nothing left to watch, so that throws.
    /// </summary>
    public void WatchEpisode()
    {
        if (Progress.IsComplete)
            throw new InvalidOperationException($"{DisplayName} has no episodes left to watch.");

        // Progress is a record with validation in its constructor: make the next one, don't edit this one.
        Progress = new Progress(Progress.Seen + 1, Progress.Total);
        Status = Progress.IsComplete ? Status.Finished : Status.Watching;
    }

    // Multiplying nullables gives null if either is: an unknown count or an unknown length stays unknown.
    protected override int? MinutesToFinish => Progress.Left * RuntimeMinutes;

    public override string Describe()
    {
        var perEpisode = RuntimeMinutes is { } minutes ? $" · {minutes} min/ep" : "";
        return DescribeWith($"series {Progress}{perEpisode}");
    }
}