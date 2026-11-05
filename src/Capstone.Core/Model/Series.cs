namespace Capstone.Core.Model;

/// <summary>
/// A series: episodes are numbers inside it (<see cref="Progress"/>), not items of their own.
/// <see cref="Title.RuntimeMinutes"/> is the length of one episode.
/// </summary>
public sealed class Series : Title
{
    /// <summary>Episodes seen and in total. Every series has one; a film never does.</summary>
    public required Progress Progress { get; set; }

    // Multiplying nullables gives null if either is: an unknown count or an unknown length stays unknown.
    protected override int? MinutesToFinish => Progress.Left * RuntimeMinutes;

    public override string Describe()
    {
        var perEpisode = RuntimeMinutes is { } minutes ? $" · {minutes} min/ep" : "";
        return DescribeWith($"series {Progress}{perEpisode}");
    }
}
