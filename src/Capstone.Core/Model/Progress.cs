namespace Capstone.Core.Model;

/// <summary>
/// How far into a series you are. Episodes are numbers inside a series, not items of their own.
/// A record: two Progress values with the same numbers are the same progress.
/// </summary>
public sealed record Progress
{
    public Progress(int seen, int? total)
    {
        if (total is < 1)
            throw new ArgumentOutOfRangeException(nameof(total), total, "A series has at least one episode.");
        if (seen < 0)
            throw new ArgumentOutOfRangeException(nameof(seen), seen, "Episodes seen can't be negative.");
        if (seen > total)
            throw new ArgumentOutOfRangeException(nameof(seen), seen, $"Can't have seen more than {total} episodes.");

        Seen = seen;
        Total = total;
    }

    public int Seen { get; }

    /// <summary>Null means "still airing, final count unknown", not zero episodes.</summary>
    public int? Total { get; }

    /// <summary>Only a series with a known end can be complete.</summary>
    public bool IsComplete => Total is { } total && Seen == total;

    /// <summary>Episodes still to watch, or null if nobody knows yet.</summary>
    public int? Left => Total - Seen;

    public override string ToString() => $"{Seen}/{Total?.ToString() ?? "?"}";
}
