using Capstone.Core.Model;
using Capstone.Core.Search;
using Capstone.Core.Storage;

namespace Capstone.Tests;

public class ItemSearchTests
{
    private static Watchlist Sample()
    {
        var ghibli = new Franchise { Name = "Studio Ghibli" };
        var spirited = new Movie { Id = "tt-0001", Name = "Spirited Away", Year = 2001, Genres = ["Fantasy"] };
        spirited.JoinFranchise(ghibli);

        var watchlist = new Watchlist();
        watchlist.Add(spirited);
        watchlist.Add(new Series
        {
            Id = "tt-0009", Name = "Breaking Bad", Year = 2008, Genres = ["Crime", "Drama"],
            Progress = new Progress(0, 62),
        });
        return watchlist;
    }

    [Fact]
    public void A_title_is_found_by_its_franchise_and_genre()
    {
        var found = ItemSearch.Find(Sample(), "ghibli fantasy");

        Assert.Equal("tt-0001", Assert.Single(found).Id);
    }

    [Fact]
    public void A_title_is_found_by_its_year()
    {
        var found = ItemSearch.Find(Sample(), "2008");

        Assert.Equal("tt-0009", Assert.Single(found).Id);
    }

    [Fact]
    public void A_null_store_is_rejected()
    {
        Assert.Throws<ArgumentNullException>(() => ItemSearch.Find(null!, "x"));
    }
}
