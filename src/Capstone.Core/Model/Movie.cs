namespace Capstone.Core.Model;

/// <summary>A film: watched in one sitting, so what matters is how long that sitting is.</summary>
public sealed class Movie : Title
{
    public override string Describe() => DescribeWith($"film · {Length}");

    protected override int? MinutesToFinish => RuntimeMinutes;

    private string Length => RuntimeMinutes is { } minutes
        ? $"{minutes / 60}h {minutes % 60:00}m"
        : "runtime unknown";
}
