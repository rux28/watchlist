using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;

namespace Capstone.Tests;

// Tests over our own domain rules: the things the Lab 02 contract never checked.
public class TitleTests
{
    private static Title SpiritedAway() => new Movie { Id = "tt-0001", Name = "Spirited Away", Year = 2001 };

    [Theory]
    [InlineData(1887)]
    [InlineData(2101)]
    [InlineData(0)]
    public void A_year_outside_1888_to_2100_is_rejected(int year)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Movie { Id = "x", Name = "Old film", Year = year });
    }

    [Theory]
    [InlineData(1888)]
    [InlineData(2100)]
    public void A_year_on_the_boundary_is_accepted(int year)
    {
        var title = new Movie { Id = "x", Name = "Edge", Year = year };

        Assert.Equal(year, title.Year);
    }

    [Fact]
    public void A_blank_name_is_rejected()
    {
        Assert.Throws<ArgumentException>(() => new Movie { Id = "x", Name = "  ", Year = 2001 });
    }

    [Theory]
    [InlineData(-0.5)]
    [InlineData(10.5)]
    public void A_rating_outside_0_to_10_is_rejected(double rating)
    {
        var title = SpiritedAway();

        Assert.Throws<ArgumentOutOfRangeException>(() => title.Rating = rating);
    }

    [Fact]
    public void Not_rated_is_not_the_same_as_zero()
    {
        var unrated = SpiritedAway();
        var zero = SpiritedAway();

        zero.Rating = 0;

        Assert.Null(unrated.Rating);
        Assert.Contains("not rated", unrated.Describe());
        Assert.Contains("0/10", zero.Describe());
    }

    [Fact]
    public void Genres_are_trimmed_and_deduplicated_ignoring_case()
    {
        var title = new Movie { Id = "x", Name = "Ghibli", Year = 2001, Genres = [" Fantasy ", "fantasy", "", "Family"] };

        Assert.Equal(["Fantasy", "Family"], title.Genres);
    }

    [Fact]
    public void Joining_another_franchise_leaves_the_first_one()
    {
        var ghibli = new Franchise { Name = "Studio Ghibli" };
        var other = new Franchise { Name = "Something Else" };
        var title = SpiritedAway();

        title.JoinFranchise(ghibli);
        title.JoinFranchise(other);

        Assert.Same(other, title.Franchise);
        Assert.Empty(ghibli.Titles);
        Assert.Same(title, Assert.Single(other.Titles));
    }

    [Fact]
    public void Leaving_every_franchise_with_null_does_not_crash()
    {
        var ghibli = new Franchise { Name = "Studio Ghibli" };
        var title = SpiritedAway();
        title.JoinFranchise(ghibli);

        var ex = Record.Exception(() => title.JoinFranchise(null));

        Assert.Null(ex);
        Assert.Null(title.Franchise);
        Assert.Empty(ghibli.Titles);
    }

    [Fact]
    public void Titles_naming_the_same_franchise_share_one_object()
    {
        var mapper = new TitleMapper();

        var a = mapper.FromDto(new TitleDto("tt-1", "Spirited Away", 2001, null, null, null, null, null, null, "Studio Ghibli"));
        var b = mapper.FromDto(new TitleDto("tt-2", "Totoro", 1988, null, null, null, null, null, null, "studio ghibli "));

        Assert.NotNull(a);
        Assert.NotNull(b);
        Assert.Same(a.Franchise, b.Franchise);
        Assert.Equal(2, a.Franchise!.Titles.Count);
    }

    [Fact]
    public void A_dto_with_more_episodes_seen_than_exist_is_rejected()
    {
        var dto = new TitleDto("tt-9", "Andor", 2022, null, 45, Status.Watching, null, 30, 24, null);

        Assert.Null(new TitleMapper().FromDto(dto));
    }

    [Fact]
    public void The_watchlist_rejects_a_duplicate_id_and_looks_ids_up_exactly()
    {
        var watchlist = new Watchlist();
        watchlist.Add(SpiritedAway());

        Assert.Throws<ArgumentException>(() => watchlist.Add(SpiritedAway()));
        Assert.NotNull(watchlist.FindById("tt-0001"));
        Assert.Null(watchlist.FindById("TT-0001"));
    }
}
