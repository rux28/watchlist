using Capstone.Core.Model;
using Capstone.Core.Queries;
using Capstone.Core.Search;
using Capstone.Core.Storage;
using Capstone.Core.Tracking;
using Capstone.Core.Web;

// Lab 02–08: load the watchlist from data/watchlist.json, show it, search it,
// count the hours, answer five questions about it, and remember what changed.
// dotnet run --project src/Capstone.App                       → local files only
// dotnet run --project src/Capstone.App -- --search "ghibli"  → only the matches (name, genres, franchise)
// dotnet run --project src/Capstone.App -- --watch tt-0005    → one more episode of that series, saved
// dotnet run --project src/Capstone.App -- --online           → also asks Jikan for one anime

var watchlist = new Watchlist();

// Lab 06: subscribed before the load, or they would miss every title in the file.
var hoursLeft = new HoursLeftCounter();
var log = new ActivityLog();
watchlist.ItemAdded += hoursLeft.OnItemAdded;
watchlist.ItemAdded += log.OnItemAdded;

// Lab 08: the list lives in data/watchlist.json and outlives the program: loaded here, saved after every change.
// A broken file stops the app rather than quietly starting with an empty list.
var savePath = DataFile();

try
{
    // ReadAsync rather than LoadAsync: the titles go into *this* watchlist, so both subscribers hear them.
    foreach (var title in await WatchlistFile.ReadAsync(savePath))
        watchlist.Add(title);
    Console.WriteLine($"Loaded {watchlist.Count} titles from {savePath}");
}
catch (InvalidDataException ex)
{
    Console.Error.WriteLine($"Can't read the watchlist: {ex.Message}");
    Console.Error.WriteLine("Nothing was changed. Fix or move that file and run again.");
    return 1;
}

// Lab 08: something worth saving. --watch tt-0005 sees one more episode of that series, and the save remembers it.
var watchAt = Array.IndexOf(args, "--watch");
if (watchAt >= 0 && watchAt + 1 < args.Length)
{
    switch (watchlist[args[watchAt + 1]])
    {
        case Series { Progress.IsComplete: true } done:
            Console.WriteLine($"{done.DisplayName} is already finished.");
            break;
        case Series series:
            series.WatchEpisode();
            await WatchlistFile.SaveAsync(watchlist, savePath);
            Console.WriteLine(
                $"Watched an episode of {series.DisplayName}: now {series.Progress}, {series.Status}. Saved.");
            break;
        case { } other:
            Console.WriteLine($"{other.DisplayName} isn't a series; films don't have episodes.");
            break;
        default:
            Console.WriteLine($"No title with Id '{args[watchAt + 1]}'.");
            break;
    }
}

var searchAt = Array.IndexOf(args, "--search");
var query = searchAt >= 0 && searchAt + 1 < args.Length ? args[searchAt + 1] : "";
var shown = ItemSearch.Find(watchlist, query);

Console.WriteLine(query.Length == 0
    ? $"{watchlist.Count} titles loaded:"
    : $"{shown.Count} of {watchlist.Count} match \"{query}\":");
// Lab 04: one loop over the base type. Each title describes itself (the override decides: film or series),
// and the switch expressions in TitleLabels sort it from the outside.
foreach (var title in shown.OfType<Title>())
    Console.WriteLine($"  {TitleLabels.Kind(title),-6} {title.Describe()} → {TitleLabels.Hint(title)}");

// A franchise isn't a title and isn't in the watchlist, but it is IDescribable too: same call, different type.
Console.WriteLine("Franchises:");
// Read off the titles rather than the seed mapper: after the first run the titles come from the save file.
foreach (IDescribable franchise in watchlist.OfType<Title>().Select(t => t.Franchise).OfType<Franchise>().Distinct())
    Console.WriteLine($"  {franchise.Describe()}");

// Lab 06: one event, two subscribers, two different results.
Console.WriteLine($"Hours left: {hoursLeft.HoursLeft:0.#} ({hoursLeft.UnknownTitles} more of unknown length)");
Console.WriteLine($"Log has {log.Lines.Count} entries, the latest:");
foreach (var line in log.Lines.TakeLast(3))
    Console.WriteLine($"  {line}");

// Functions as parameters. TitleFilters.WithStatus's lambda remembers the status; this one writes to `films` out here.
var films = 0;
watchlist.ForEach(item =>
{
    if (item is Movie)
        films++;
});
var watching = watchlist.Keep(TitleFilters.WithStatus(Status.Watching));
Console.WriteLine($"{films} films, {watchlist.Count - films} series, {watching.Count} being watched now.");

// Lab 07: five questions about the list, each one a LINQ chain (see Capstone.Core/Queries).
// The time budget: hours left, and what that is in evenings. Unknown lengths are named, not hidden.
const double hoursPerEvening = 2.5;
Console.WriteLine("Five questions:");
Console.WriteLine($"  Hours left on the list: {watchlist.HoursLeft():0.#} " +
                  $"(+{watchlist.UnknownLengthCount()} of unknown length), " +
                  $"{watchlist.EveningsLeft(hoursPerEvening)} evenings at {hoursPerEvening}h a night");
Console.WriteLine($"  Genre I drop most: {watchlist.MostDroppedGenre() ?? "nothing dropped yet"}");
Console.WriteLine("  Average rating per franchise:");
foreach (var rating in watchlist.AverageRatingByFranchise())
    Console.WriteLine($"    {rating.Franchise}: {rating.AverageRating:0.0} ({rating.RatedTitles} rated)");
var droppedEarly = watchlist.DroppedBeforeHalfway();
Console.WriteLine($"  Dropped before halfway: {(droppedEarly.Count == 0 ? "none" : droppedEarly.OneLine())}");
Console.WriteLine($"  Longest film I've finished: {watchlist.LongestFinishedFilm()?.DisplayName ?? "none yet"}");
Console.WriteLine($"  By status: {string.Join(", ", watchlist.CountByStatus().Select(kv => $"{kv.Key} {kv.Value}"))}");

if (args.Contains("--online"))
{
    // One HttpClient for the program's lifetime. BaseAddress ends with '/', relative paths don't start with one.
    using var http = new HttpClient
        { BaseAddress = new Uri("https://api.jikan.moe/v4/"), Timeout = TimeSpan.FromSeconds(10) };
    var api = new JikanClient(http);
    try
    {
        var fmab = await api.GetAnimeAsync(5114); // Fullmetal Alchemist: Brotherhood
        Console.WriteLine(fmab is null ? "Jikan doesn't know that one." : $"From Jikan: {fmab.Describe()}");
    }
    catch (HttpRequestException ex)
    {
        Console.WriteLine($"Jikan unreachable: {ex.Message}");
    }
    catch (TaskCanceledException)
    {
        Console.WriteLine("Jikan took too long.");
    }
}

return 0;

// The watchlist.json in the project folder, the one you see in the repo, not the copy the build puts in bin.
// Walks up from bin/Debug/net9.0 until it finds Capstone.App.csproj. Run from anywhere else, the copy next to the app is used.
static string DataFile()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "Capstone.App.csproj")))
            return Path.Combine(dir.FullName, "data", "watchlist.json");
    }

    return Path.Combine(AppContext.BaseDirectory, "data", "watchlist.json");
}