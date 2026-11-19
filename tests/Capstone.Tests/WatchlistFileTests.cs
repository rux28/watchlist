using Capstone.Core.Model;
using Capstone.Core.Storage;

namespace Capstone.Tests;

// Lab 08: the watchlist on disk. What the contract tests don't look at: franchises, a series still airing,
// and the seed file's rows that never wrote down their kind.
public sealed class WatchlistFileTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "watchlist-tests", Guid.NewGuid().ToString("N"));

    private string PathTo(string name = "watchlist.json") => Path.Combine(_folder, name);

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static Watchlist Sample()
    {
        var ghibli = new Franchise { Name = "Studio Ghibli", Studio = "Ghibli" };
        var spirited = new Movie
        {
            Id = "tt-0001", Name = "Spirited Away", Year = 2001, Genres = ["Fantasy", "Adventure"],
            RuntimeMinutes = 125, Status = Status.Finished, Rating = 9.5,
        };
        var totoro = new Movie { Id = "tt-0002", Name = "My Neighbor Totoro", Year = 1988 };
        spirited.JoinFranchise(ghibli);
        totoro.JoinFranchise(ghibli);

        var onePiece = new Series
        {
            Id = "tt-0007", Name = "One Piece", Year = 1999, RuntimeMinutes = 24, Status = Status.Watching,
            Progress = new Progress(320, null),
        };

        var list = new Watchlist();
        list.Add(spirited);
        list.Add(onePiece);
        list.Add(totoro);
        return list;
    }

    [Fact]
    public async Task Progress_survives_to_the_episode_even_with_no_final_count()
    {
        await WatchlistFile.SaveAsync(Sample(), PathTo());

        var loaded = await WatchlistFile.LoadAsync(PathTo());

        var onePiece = Assert.IsType<Series>(loaded["tt-0007"]);
        Assert.Equal(new Progress(320, null), onePiece.Progress);
    }

    [Fact]
    public async Task Titles_of_one_franchise_come_back_sharing_one_franchise_with_its_studio()
    {
        await WatchlistFile.SaveAsync(Sample(), PathTo());

        var loaded = await WatchlistFile.LoadAsync(PathTo());

        var spirited = (Title)loaded["tt-0001"]!;
        var totoro = (Title)loaded["tt-0002"]!;
        Assert.Same(spirited.Franchise, totoro.Franchise);
        Assert.Equal("Ghibli", spirited.Franchise!.Studio);
        Assert.Equal(2, spirited.Franchise.Titles.Count);
        Assert.Null(((Title)loaded["tt-0007"]!).Franchise);
    }

    [Fact]
    public async Task A_watched_episode_is_still_watched_after_a_save_and_a_load()
    {
        var list = Sample();
        ((Series)list["tt-0007"]!).WatchEpisode();
        await WatchlistFile.SaveAsync(list, PathTo());

        var loaded = await WatchlistFile.LoadAsync(PathTo());

        Assert.Equal(321, ((Series)loaded["tt-0007"]!).Progress.Seen);
    }

    [Fact]
    public async Task A_row_without_a_kind_is_read_from_its_episodes_like_the_seed_file()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(PathTo(), """
                                               [
                                                 { "id": "tt-1", "name": "Dune", "year": 2021, "runtimeMinutes": 155 },
                                                 { "id": "tt-2", "name": "Loki", "year": 2021, "episodesSeen": 8, "episodesTotal": 12 }
                                               ]
                                               """, TestContext.Current.CancellationToken);

        var loaded = await WatchlistFile.LoadAsync(PathTo());

        Assert.IsType<Movie>(loaded["tt-1"]);
        Assert.IsType<Series>(loaded["tt-2"]);
    }

    [Theory]
    [InlineData(
        """[ { "id": "tt-1", "name": "Dune", "year": 2021, "kind": "Series" } ]""")] // a series with no progress
    [InlineData("""[ { "id": "tt-1", "name": "Dune", "year": 2021, "kind": "Podcast" } ]""")] // a kind we don't have
    [InlineData(
        """[ { "id": "tt-1", "name": "Dune", "year": 2021 }, { "id": "tt-1", "name": "Dune", "year": 2021 } ]""")] // same Id twice
    [InlineData("""[ { "id": "tt-1", "name": "", "year": 2021 } ]""")] // a title with no name
    public async Task One_bad_row_makes_the_whole_file_unreadable(string json)
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(PathTo(), json, TestContext.Current.CancellationToken);

        await Assert.ThrowsAsync<InvalidDataException>(() => WatchlistFile.LoadAsync(PathTo()));
    }
}