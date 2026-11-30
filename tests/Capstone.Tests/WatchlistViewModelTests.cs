using Capstone.Core.Model;
using Capstone.Core.Storage;
using Capstone.Core.ViewModels;

namespace Capstone.Tests;

// Lab 09: what the window adds on top of the contract: the status filter, the episode button, the five questions,
// and loading and saving the same file the console uses. All of it driven without a window.
public sealed class WatchlistViewModelTests : IDisposable
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "watchlist-vm-tests", Guid.NewGuid().ToString("N"));

    private string SavePath => Path.Combine(_folder, "watchlist.json");

    public void Dispose()
    {
        if (Directory.Exists(_folder))
            Directory.Delete(_folder, recursive: true);
    }

    private static Series Series(string id, int seen, int? total, Status status = Status.Watching) => new()
    {
        Id = id, Name = $"Show {id}", Year = 2020, Genres = ["Drama"], RuntimeMinutes = 30,
        Progress = new Progress(seen, total), Status = status,
    };

    private static Movie Film(string id, Status status = Status.Planned) => new()
    {
        Id = id, Name = $"Film {id}", Year = 2001, Genres = ["Fantasy"], RuntimeMinutes = 120, Status = status,
    };

    private static (Watchlist List, WatchlistViewModel Vm) Open(params Title[] titles)
    {
        var list = new Watchlist();
        foreach (var title in titles)
            list.Add(title);
        return (list, new WatchlistViewModel(list));
    }

    [Fact]
    public void The_status_filter_shows_only_that_status()
    {
        var (_, vm) = Open(Series("s1", 3, 10), Film("f1"), Series("s2", 0, 5, Status.Planned));

        vm.StatusFilter = nameof(Status.Watching);

        Assert.Equal(["s1"], vm.Items.Select(i => i.Id));
    }

    [Fact]
    public void Search_also_finds_a_title_by_its_genre()
    {
        var (_, vm) = Open(Series("s1", 3, 10), Film("f1"));

        vm.Filter = "fantasy";

        Assert.Equal(["f1"], vm.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task Watching_an_episode_moves_the_progress_bar()
    {
        var series = Series("s1", 4, 8);
        var (_, vm) = Open(series);
        vm.Selected = series;

        await vm.WatchEpisodeCommand.ExecuteAsync();

        Assert.Equal(5, series.Progress.Seen);
        Assert.Equal(62.5, vm.ProgressPercent);
    }

    [Fact]
    public async Task The_last_episode_finishes_the_series_and_greys_the_button_out()
    {
        var series = Series("s1", 9, 10);
        var (_, vm) = Open(series);
        vm.Selected = series;

        await vm.WatchEpisodeCommand.ExecuteAsync();

        Assert.Equal(Status.Finished, series.Status);
        Assert.False(vm.WatchEpisodeCommand.CanExecute(null));
    }

    [Fact]
    public void A_film_has_no_episode_to_watch()
    {
        var film = Film("f1");
        var (_, vm) = Open(film);

        vm.Selected = film;

        Assert.False(vm.WatchEpisodeCommand.CanExecute(null));
    }

    [Fact]
    public void A_question_button_shows_that_question_and_its_answer()
    {
        var (_, vm) = Open(Film("f1", Status.Finished));
        Assert.Equal("Pick a question above.", vm.Question);

        vm.AskCommand.Execute("longest");

        Assert.Equal("What's the longest film I've finished?", vm.Question);
        Assert.Equal("Film f1 (2001), 120 minutes.", vm.Answer);
    }

    [Fact]
    public void The_answer_on_screen_follows_the_list()
    {
        var (list, vm) = Open(Film("f1")); // 2 hours left
        vm.AskCommand.Execute("hours");
        Assert.StartsWith("2 hours", vm.Answer);

        var announced = new List<string?>();
        vm.PropertyChanged += (_, e) => announced.Add(e.PropertyName);
        list.Add(Film("f2"));

        Assert.StartsWith("4 hours", vm.Answer);
        Assert.Contains(nameof(vm.Answer), announced);
    }

    [Fact]
    public async Task An_episode_watched_in_the_window_is_still_there_after_a_restart()
    {
        await WatchlistFile.SaveAsync(Open(Series("s1", 2, 10)).List, SavePath);
        var first = new WatchlistViewModel(new Watchlist(), SavePath);
        await first.LoadAsync();
        first.Selected = first.Items.Single();

        await first.WatchEpisodeCommand.ExecuteAsync();

        var reopened = new WatchlistViewModel(new Watchlist(), SavePath);
        await reopened.LoadAsync();
        var series = Assert.IsType<Series>(reopened.Items.Single());
        Assert.Equal(3, series.Progress.Seen);
    }

    [Fact]
    public async Task A_broken_file_is_reported_and_never_overwritten()
    {
        Directory.CreateDirectory(_folder);
        await File.WriteAllTextAsync(SavePath, "this is not json", TestContext.Current.CancellationToken);
        var vm = new WatchlistViewModel(new Watchlist(), SavePath);

        await vm.LoadAsync();
        vm.AddCommand.Execute(Film("f1"));
        vm.Selected = vm.Items.Single();
        vm.RemoveCommand.Execute(null); // a change that would normally save

        Assert.StartsWith("Removed", vm.Message);
        Assert.Contains("Not saved", vm.Message);
        Assert.Equal("this is not json", await File.ReadAllTextAsync(SavePath, TestContext.Current.CancellationToken));
    }
}