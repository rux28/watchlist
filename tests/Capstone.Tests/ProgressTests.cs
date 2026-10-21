using Capstone.Core.Model;

namespace Capstone.Tests;

// A series' progress: episodes are numbers inside it, and a still-airing series has no final count.
public class ProgressTests
{
    [Theory]
    [InlineData(-1, 10)]
    [InlineData(11, 10)]
    [InlineData(0, 0)]
    public void Impossible_episode_counts_are_rejected(int seen, int total)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Progress(seen, total));
    }

    [Fact]
    public void Watching_the_last_episode_completes_the_series()
    {
        Assert.False(new Progress(23, 24).IsComplete);
        Assert.True(new Progress(24, 24).IsComplete);
    }

    [Fact]
    public void A_series_still_airing_is_never_complete_and_has_unknown_episodes_left()
    {
        var onePiece = new Progress(320, null);

        Assert.False(onePiece.IsComplete);
        Assert.Null(onePiece.Left);
        Assert.Equal("320/?", onePiece.ToString());
    }

    [Fact]
    public void Episodes_left_counts_what_is_still_to_watch()
    {
        Assert.Equal(4, new Progress(8, 12).Left);
    }

    [Fact]
    public void Two_progresses_with_the_same_numbers_are_equal()
    {
        Assert.Equal(new Progress(3, 16), new Progress(3, 16));
    }
}
