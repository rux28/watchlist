using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Tests;

// Lab 04: films and series describe themselves differently, and the switch expressions sort them.
public class TitleKindTests
{
    private static Movie Film(int minutes, Status status = Status.Planned) =>
        new() { Id = "mv-1", Name = "The Return of the King", Year = 2003, RuntimeMinutes = minutes, Status = status };

    private static Series Show(int seen, int? total, Status status = Status.Watching) =>
        new() { Id = "tv-1", Name = "Loki", Year = 2021, Status = status, Progress = new Progress(seen, total) };

    [Fact]
    public void A_film_talks_about_its_runtime_and_a_series_about_its_episodes()
    {
        Assert.Contains("film · 3h 21m", Film(201).Describe());
        Assert.Contains("series 8/12", Show(8, 12).Describe());
    }

    [Fact]
    public void Called_through_the_base_type_the_override_still_decides()
    {
        Title[] titles = [Film(125), Show(1, 6)];

        Assert.Contains("film", titles[0].Describe());
        Assert.Contains("series", titles[1].Describe());
    }

    [Theory]
    [InlineData(201, "block an evening")]
    [InlineData(90, "a quick one")]
    [InlineData(125, "one evening")]
    public void A_film_is_hinted_by_its_length(int minutes, string hint)
    {
        Assert.Equal(hint, TitleLabels.Hint(Film(minutes)));
    }

    [Theory]
    [InlineData(10, 12, "almost done")]
    [InlineData(4, 12, "8 episodes to go")]
    [InlineData(320, null, "still airing")]
    public void A_series_is_hinted_by_what_is_left(int seen, int? total, string hint)
    {
        Assert.Equal(hint, TitleLabels.Hint(Show(seen, total)));
    }

    [Fact]
    public void Status_wins_over_kind_in_the_hint()
    {
        Assert.Equal("done", TitleLabels.Hint(Film(201, Status.Finished)));
        Assert.Equal("dropped", TitleLabels.Hint(Show(3, 16, Status.Dropped)));
    }

    [Fact]
    public void Something_that_is_not_a_title_gets_the_fallback_kind()
    {
        Assert.Equal("Film", TitleLabels.Kind(Film(100)));
        Assert.Equal("Series", TitleLabels.Kind(Show(0, 10)));
        Assert.Equal("Not a title", TitleLabels.Kind(new ForeignItem("x", "Not ours")));
        Assert.Throws<ArgumentNullException>(() => TitleLabels.Kind(null!));
    }

    [Fact]
    public void The_mapper_brings_each_kind_back_as_its_own_kind()
    {
        var mapper = new TitleMapper();

        var film = mapper.FromJson(mapper.ToJson(Film(201)));
        var show = mapper.FromJson(mapper.ToJson(Show(8, 12)));

        Assert.IsType<Movie>(film);
        Assert.Equal(new Progress(8, 12), Assert.IsType<Series>(show).Progress);
    }

    [Fact]
    public void Watching_the_last_episode_finishes_the_series()
    {
        var show = Show(11, 12, Status.Planned);

        show.WatchEpisode();

        Assert.Equal(new Progress(12, 12), show.Progress);
        Assert.Equal(Status.Finished, show.Status);
        Assert.Throws<InvalidOperationException>(show.WatchEpisode);
    }

    [Fact]
    public void Watching_an_episode_of_a_planned_series_starts_it()
    {
        var show = Show(0, 12, Status.Planned);

        show.WatchEpisode();

        Assert.Equal(Status.Watching, show.Status);
    }

    [Fact]
    public void A_title_is_found_by_its_exact_display_name_only()
    {
        var watchlist = new Watchlist();
        watchlist.AddAll(Film(201), Show(8, 12));

        Assert.True(watchlist.TryFindByName("Loki (2021)", out var found));
        Assert.Equal("tv-1", found.Id);
        Assert.False(watchlist.TryFindByName("loki (2021)", out found));
        Assert.Null(found);
    }
}