using Capstone.Core.Model;
using Capstone.Core.Queries;
using SharpQuest.Contracts;

namespace Capstone.Tests;

// Lab 07: the five questions, asked of a small list whose answers I can work out by hand.
public class WatchlistQuestionsTests
{
    private static readonly Franchise Ghibli = new() { Name = "Studio Ghibli" };
    private static readonly Franchise Rings = new() { Name = "The Lord of the Rings" };

    private static Movie Film(string id, int? minutes, Status status, double? rating = null,
        Franchise? franchise = null, params string[] genres)
    {
        var film = new Movie
        {
            Id = id, Name = $"Film {id}", Year = 2001, RuntimeMinutes = minutes, Status = status, Rating = rating,
            Genres = genres,
        };
        film.JoinFranchise(franchise);
        return film;
    }

    private static Series Show(string id, int seen, int? total, int? minutes, Status status, double? rating = null,
        Franchise? franchise = null, params string[] genres)
    {
        var show = new Series
        {
            Id = id, Name = $"Show {id}", Year = 2022, RuntimeMinutes = minutes, Status = status, Rating = rating,
            Progress = new Progress(seen, total), Genres = genres,
        };
        show.JoinFranchise(franchise);
        return show;
    }

    [Fact]
    public void Hours_left_counts_only_what_is_still_to_watch_and_of_known_length()
    {
        IItem[] items =
        [
            Film("a", 120, Status.Planned),                // 120
            Film("b", 200, Status.Finished),               // 0: already seen
            Show("c", 2, 6, 30, Status.Watching),          // 4 × 30 = 120
            Show("d", 1, 10, 60, Status.Dropped),          // 0: given up
            Show("e", 100, null, 24, Status.Watching),     // unknown: still airing
        ];

        Assert.Equal(4.0, items.HoursLeft(), precision: 6);
    }

    [Fact]
    public void Titles_of_unknown_length_still_to_watch_are_counted_separately()
    {
        IItem[] items =
        [
            Film("a", null, Status.Planned),               // no runtime on record
            Film("b", null, Status.Finished),              // unknown, but already seen: costs nothing
            Show("c", 100, null, 24, Status.Watching),     // still airing
            Show("d", 2, 6, 30, Status.Watching),          // known
        ];

        Assert.Equal(2, items.UnknownLengthCount());
    }

    [Theory]
    [InlineData(2.0, 3)]   // 5 hours at 2 a night: two full evenings and a half one
    [InlineData(2.5, 2)]   // exactly two
    [InlineData(10.0, 1)]
    public void Evenings_left_rounds_a_part_evening_up(double hoursPerEvening, int evenings)
    {
        IItem[] items = [Film("a", 180, Status.Planned), Show("b", 0, 4, 30, Status.Planned)];   // 3h + 2h

        Assert.Equal(evenings, items.EveningsLeft(hoursPerEvening));
    }

    [Fact]
    public void Nothing_left_is_no_evenings()
    {
        IItem[] items = [Film("a", 180, Status.Finished)];

        Assert.Equal(0, items.EveningsLeft(2));
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    public void An_evening_with_no_time_in_it_is_a_programming_error(double hoursPerEvening)
    {
        IItem[] items = [Film("a", 180, Status.Planned)];

        Assert.Throws<ArgumentOutOfRangeException>(() => items.EveningsLeft(hoursPerEvening));
    }

    [Fact]
    public void The_most_dropped_genre_ignores_case_and_breaks_a_tie_alphabetically()
    {
        IItem[] items =
        [
            Show("a", 1, 10, 40, Status.Dropped, genres: ["Fantasy", "Drama"]),
            Film("b", 100, Status.Dropped, genres: ["fantasy"]),
            Film("c", 100, Status.Dropped, genres: ["Drama"]),
            Film("d", 100, Status.Finished, genres: ["Comedy", "Comedy2"]),
        ];

        // Drama 2, Fantasy 2: a tie, broken alphabetically.
        Assert.Equal("Drama", items.MostDroppedGenre());
    }

    [Fact]
    public void Nothing_dropped_means_no_most_dropped_genre()
    {
        IItem[] items = [Film("a", 100, Status.Finished, genres: ["Drama"])];

        Assert.Null(items.MostDroppedGenre());
    }

    [Fact]
    public void Average_rating_per_franchise_skips_the_unrated_and_the_unfranchised()
    {
        IItem[] items =
        [
            Film("a", 125, Status.Finished, 9, Ghibli),
            Film("b", 86, Status.Finished, 7, Ghibli),
            Film("c", 100, Status.Planned, null, Ghibli),  // not rated: not a zero
            Film("d", 178, Status.Finished, 9.5, Rings),
            Film("e", 90, Status.Finished, 2),              // no franchise
        ];

        var ratings = items.AverageRatingByFranchise();

        Assert.Equal(
            [new FranchiseRating("The Lord of the Rings", 9.5, 1), new FranchiseRating("Studio Ghibli", 8, 2)],
            ratings);
    }

    [Fact]
    public void Dropped_before_halfway_needs_a_known_end_and_less_than_half_seen()
    {
        IItem[] items =
        [
            Show("early", 3, 16, 60, Status.Dropped),       // yes
            Show("half", 5, 10, 60, Status.Dropped),        // exactly half: no
            Show("airing", 1, null, 24, Status.Dropped),    // no end, no halfway
            Show("going", 1, 10, 60, Status.Watching),      // not dropped
        ];

        Assert.Equal(["early"], items.DroppedBeforeHalfway().Select(s => s.Id));
    }

    [Fact]
    public void The_longest_finished_film_ignores_unfinished_ones_and_series()
    {
        IItem[] items =
        [
            Film("short", 90, Status.Finished),
            Film("long", 201, Status.Finished),
            Film("longer", 240, Status.Planned),
            Show("show", 24, 24, 600, Status.Finished),
        ];

        Assert.Equal("long", items.LongestFinishedFilm()?.Id);
    }

    [Fact]
    public void No_finished_film_means_no_longest()
    {
        IItem[] items = [Film("a", 120, Status.Planned)];

        Assert.Null(items.LongestFinishedFilm());
    }

    [Fact]
    public void Every_status_is_counted_even_an_empty_one()
    {
        IItem[] items = [Film("a", 120, Status.Planned), Film("b", 90, Status.Planned), Film("c", 90, Status.Dropped)];

        var counts = items.CountByStatus();

        Assert.Equal(2, counts[Status.Planned]);
        Assert.Equal(0, counts[Status.Watching]);
        Assert.Equal(1, counts[Status.Dropped]);
    }

    [Fact]
    public void One_line_joins_the_display_names_in_order()
    {
        IItem[] items = [Film("a", 120, Status.Planned), Film("b", 90, Status.Planned)];

        Assert.Equal("Film a (2001), Film b (2001)", items.OneLine());
        Assert.True(Array.Empty<IItem>().IsEmpty());
    }
}
