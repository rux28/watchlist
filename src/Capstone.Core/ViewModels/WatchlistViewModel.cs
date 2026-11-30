using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows.Input;
using Capstone.Core.Model;
using Capstone.Core.Queries;
using Capstone.Core.Search;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

namespace Capstone.Core.ViewModels;

/// <summary>
/// What the window shows, as plain C#: the list, the search box, the status filter, the selection, the buttons,
/// the five questions and the activity log. What the console app does, behind properties and commands.
/// It has never heard of a Button, which is why the tests can drive it without a screen.
/// </summary>
public sealed class WatchlistViewModel : ICatalogueViewModel
{
    private const string AllStatuses = "All";
    private const double HoursPerEvening = 2.5;

    private readonly Watchlist _watchlist;
    private readonly string? _savePath;
    private readonly SearchMatcher _matcher = SearchMatcher.Create();

    // Observable, so the window hears every Add and Remove. Readonly, so it is the same object forever:
    // a binding holds on to the instance it was given, and a new one would leave the window showing the old.
    private readonly ObservableCollection<IItem> _shown = [];
    private readonly RelayCommand _remove;
    private readonly AsyncRelayCommand _watchEpisode;

    private string _filter = "";
    private string _statusFilter = AllStatuses;
    private IItem? _selected;
    private string _message = "";
    private string _question = ""; // which question button was pressed last; "" before any
    private bool _loadFailed;

    /// <param name="watchlist">The store this window shows.</param>
    /// <param name="savePath">Where the list is loaded from and saved to. Null: nothing touches the disk (the tests).</param>
    public WatchlistViewModel(Watchlist watchlist, string? savePath = null)
    {
        ArgumentNullException.ThrowIfNull(watchlist);
        _watchlist = watchlist;
        _savePath = savePath;

        // Lab 06's event doing the job it was written for: the store announces, the list follows.
        _watchlist.ItemAdded += OnItemAdded;

        // Built once, here. A command made fresh on every read is one the button never hears from again.
        AddCommand = new RelayCommand(item =>
        {
            if (item is IItem title)
                _watchlist.Add(title); // through the store, so its rules apply and OnItemAdded shows it
        });
        _remove = new RelayCommand(_ => RemoveSelected(), _ => Selected is not null);
        _watchEpisode =
            new AsyncRelayCommand(WatchEpisodeAsync, () => Selected is Series { Progress.IsComplete: false });
        AskCommand = new RelayCommand(question =>
        {
            _question = question as string ?? "";
            Announce(nameof(Question));
            Announce(nameof(Answer));
        });

        Refill();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // ── The list ─────────────────────────────────────────────────────────────────────────────

    public IEnumerable<IItem> Items => _shown;

    public int Count => _shown.Count;

    /// <summary>What's typed in the search box. Same rule as the console's --search: name, genres and franchise.</summary>
    public string Filter
    {
        get => _filter;
        set
        {
            var wanted = value ?? ""; // a cleared box hands you null
            if (wanted == _filter) return; // nothing changed, nobody needs telling
            _filter = wanted;
            Announce();
            Refill();
        }
    }

    /// <summary>"All", or one of the <see cref="Status"/> names. What the status drop-down offers.</summary>
    public IReadOnlyList<string> StatusChoices { get; } = [AllStatuses, .. Enum.GetNames<Status>()];

    /// <summary>The picked status, or "All". Narrows the list together with <see cref="Filter"/>.</summary>
    public string StatusFilter
    {
        get => _statusFilter;
        set
        {
            var wanted = string.IsNullOrEmpty(value) ? AllStatuses : value;
            if (wanted == _statusFilter) return;
            _statusFilter = wanted;
            Announce();
            Refill();
        }
    }

    // ── The selection and the details panel ──────────────────────────────────────────────────

    public IItem? Selected
    {
        get => _selected;
        set
        {
            if (ReferenceEquals(value, _selected)) return;
            _selected = value;
            Announce();
            AnnounceSelection();
        }
    }

    /// <summary>One line about the selected title, for the panel beside the list. Never blank.</summary>
    public string Details => Selected switch
    {
        null => "Nothing selected. Pick a title on the left.",
        Title title => $"{title.Describe()} → {TitleLabels.Hint(title)}",
        var other => $"[{other.Id}] {other.DisplayName}",
    };

    /// <summary>True when the selection is a series: the window shows a progress bar only then.</summary>
    public bool IsSeries => Selected is Series;

    /// <summary>How far into the selected series, 0 to 100. A series still airing has no end, so no percentage.</summary>
    public double ProgressPercent => Selected is Series { Progress: { Total: { } total } progress }
        ? 100.0 * progress.Seen / total
        : 0;

    public string ProgressText => Selected is Series series
        ? $"{series.Progress} episodes{(series.Progress.Total is null ? " (still airing)" : "")}"
        : "";

    // ── The five questions ───────────────────────────────────────────────────────────────────
    // One button per question. Each passes its name to AskCommand; Question and Answer are worked out from it,
    // and Answer is announced whenever the list changes, so the one on screen is never out of date.

    /// <summary>The question being shown, in words. Before any button is pressed, an invitation to press one.</summary>
    public string Question => _question switch
    {
        "hours" => "How many hours until I clear my list?",
        "genre" => "Which genre do I drop most?",
        "franchise" => "What's my average rating per franchise?",
        "halfway" => "Which series did I drop before halfway?",
        "longest" => "What's the longest film I've finished?",
        "overview" => "What's on the list?",
        _ => "Pick a question above.",
    };

    /// <summary>The answer to <see cref="Question"/>, from the Lab 07 queries over the whole list (not just what's showing).</summary>
    public string Answer => _question switch
    {
        "hours" => $"{_watchlist.HoursLeft():0.#} hours, so {_watchlist.EveningsLeft(HoursPerEvening)} evenings " +
                   $"at {HoursPerEvening}h a night. Plus {_watchlist.UnknownLengthCount()} title(s) of unknown length.",
        "genre" => _watchlist.MostDroppedGenre() ?? "Nothing dropped yet.",
        "franchise" => Lines(_watchlist.AverageRatingByFranchise()
                .Select(r => $"{r.Franchise}: {r.AverageRating:0.0} ({r.RatedTitles} rated)"),
            "Nothing rated in any franchise yet."),
        "halfway" => Lines(_watchlist.DroppedBeforeHalfway().Select(s => $"{s.DisplayName}, at {s.Progress}"),
            "None."),
        "longest" => _watchlist.LongestFinishedFilm() is { } film
            ? $"{film.DisplayName}, {film.RuntimeMinutes} minutes."
            : "No finished film yet.",
        "overview" => Lines([
            $"{_watchlist.OfType<Movie>().Count()} films, {_watchlist.OfType<Series>().Count()} series.",
            string.Join(", ", _watchlist.CountByStatus().Select(kv => $"{kv.Key} {kv.Value}")),
            "",
            "Franchises:",
            .. _watchlist.OfType<Title>().Select(t => t.Franchise).OfType<Franchise>().Distinct()
                .Select(f => f.Describe()),
        ], ""),
        _ => "",
    };

    /// <summary>One line each, or <paramref name="none"/> when there is nothing to list.</summary>
    private static string Lines(IEnumerable<string> lines, string none)
    {
        var text = string.Join(Environment.NewLine, lines);
        return text.Length == 0 ? none : text;
    }

    /// <summary>What happened, newest first. Lab 06's log, plus everything the window does.</summary>
    public ObservableCollection<string> Activity { get; } = [];

    /// <summary>The latest thing that happened, for the status bar.</summary>
    public string Message
    {
        get => _message;
        private set
        {
            if (value == _message) return;
            _message = value;
            Announce();
        }
    }

    // ── The buttons ──────────────────────────────────────────────────────────────────────────

    public ICommand AddCommand { get; }

    public ICommand RemoveCommand => _remove;

    /// <summary>A question button. Its parameter says which question: "hours", "genre", "franchise", "halfway", "longest", "overview".</summary>
    public ICommand AskCommand { get; }

    /// <summary>One more episode of the selected series, then saved. Greyed out for a film or a finished series.</summary>
    public AsyncRelayCommand WatchEpisodeCommand => _watchEpisode;

    // ── Loading and saving ───────────────────────────────────────────────────────────────────

    /// <summary>
    /// Reads the save file into the store. Every title goes through Add, so the list fills through the event.
    /// A broken file is left alone: the window says so, and saving stays off so the next save can't overwrite it.
    /// </summary>
    public async Task LoadAsync()
    {
        if (_savePath is null) return;

        try
        {
            foreach (var title in await WatchlistFile.ReadAsync(_savePath))
                _watchlist.Add(title);
            Log($"Loaded {_watchlist.Count} titles from {Path.GetFileName(_savePath)}.");
        }
        catch (InvalidDataException ex)
        {
            _loadFailed = true;
            Log($"Can't read the watchlist: {ex.Message} Saving is off until you fix or move that file.");
        }
    }

    /// <summary>Saves the list, and says how that went, ready to put after a sentence. Never throws.</summary>
    private async Task<string> SaveAsync()
    {
        if (_savePath is null) return "";
        if (_loadFailed) return " Not saved: the file couldn't be read at start.";

        try
        {
            await WatchlistFile.SaveAsync(_watchlist, _savePath);
            return " Saved.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return $" Not saved: {ex.Message}";
        }
    }

    // ── What the buttons do ──────────────────────────────────────────────────────────────────

    private async Task WatchEpisodeAsync()
    {
        if (Selected is not Series { Progress.IsComplete: false } series) return;

        series.WatchEpisode();
        Redraw(series);
        Log($"Watched an episode of {series.DisplayName}: now {series.Progress}, {series.Status}.{await SaveAsync()}");
    }

    private void RemoveSelected()
    {
        if (Selected is not { } doomed) return; // nothing selected: do nothing, quietly

        _watchlist.Remove(doomed.Id);
        if (doomed is Title title)
            title.JoinFranchise(null); // or its franchise goes on counting it
        _shown.Remove(doomed);
        Selected = null;
        Announce(nameof(Count));
        Announce(nameof(Answer));

        // Removing is instant; saving isn't. SaveAsync never throws, so nothing is lost by not waiting here.
        _ = SaveThenLog($"Removed {doomed.DisplayName}.");
    }

    private async Task SaveThenLog(string what) => Log(what + await SaveAsync());

    // ── Keeping the list in step ─────────────────────────────────────────────────────────────

    private bool Matches(IItem item) =>
        ItemSearch.Matches(item, _filter, _matcher)
        && (_statusFilter == AllStatuses || item is Title title && title.Status.ToString() == _statusFilter);

    // One Add, not a rebuild: a rebuild announces a Reset, and the window redraws every row.
    private void OnItemAdded(IItem item)
    {
        Activity.Insert(0, $"added {item.DisplayName} [{item.Id}]");
        Announce(nameof(Answer));

        if (!Matches(item)) return;
        _shown.Add(item);
        Announce(nameof(Count));
    }

    // Filter or status changed: the same collection, emptied and filled again. Never a new one.
    private void Refill()
    {
        _shown.Clear();
        foreach (var item in _watchlist)
        {
            if (Matches(item))
                _shown.Add(item);
        }

        if (_selected is not null && !_shown.Contains(_selected))
            Selected = null;
        Announce(nameof(Count));
    }

    /// <summary>
    /// A title changed inside (an episode watched). Titles don't announce their own changes, so the row is put
    /// back in its place, which tells the list to draw it again, and everything computed from it is announced.
    /// </summary>
    private void Redraw(IItem item)
    {
        var row = _shown.IndexOf(item);
        if (row >= 0)
            _shown[row] = item;

        _selected = item; // the list may have let go of the selection while the row was replaced
        Announce(nameof(Selected));
        AnnounceSelection();
        Announce(nameof(Answer));
    }

    // Computed from Selected, so they move with it, and have to be announced with it.
    private void AnnounceSelection()
    {
        Announce(nameof(Details));
        Announce(nameof(IsSeries));
        Announce(nameof(ProgressPercent));
        Announce(nameof(ProgressText));
        _remove.RaiseCanExecuteChanged(); // or the Delete button stays grey
        _watchEpisode.RaiseCanExecuteChanged();
    }

    private void Log(string line)
    {
        Activity.Insert(0, line);
        Message = line;
    }

    // [CallerMemberName]: called from inside a setter, the compiler fills in that property's name.
    private void Announce([CallerMemberName] string property = "") =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}