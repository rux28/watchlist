using System.Text.Json;
using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Queries;
using Capstone.Core.Search;
using Capstone.Core.Storage;
using Capstone.Core.Tracking;
using Capstone.Core.Web;

// Lab 02–07: load the watchlist from JSON, skip what's invalid, show what's left, search it, count the hours,
// and answer five questions about it.
// dotnet run --project src/Capstone.App                       → local file only
// dotnet run --project src/Capstone.App -- --search "ghibli"  → only the matches (name, genres, franchise)
// dotnet run --project src/Capstone.App -- --online           → also asks Jikan for one anime

var watchlist = new Watchlist();
var mapper = new TitleMapper();
var path = Path.Combine(AppContext.BaseDirectory, "data", "watchlist.json");

// Lab 06: subscribed before the load, or they would miss every title in the file.
var hoursLeft = new HoursLeftCounter();
var log = new ActivityLog();
watchlist.ItemAdded += hoursLeft.OnItemAdded;
watchlist.ItemAdded += log.OnItemAdded;

using (var doc = JsonDocument.Parse(File.ReadAllText(path)))
{
    foreach (var element in doc.RootElement.EnumerateArray())
    {
        if (mapper.FromJson(element.GetRawText()) is { } title)
            watchlist.Add(title);
        else
            Console.WriteLine($"skipped invalid entry: {element.GetRawText()}");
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
foreach (IDescribable franchise in mapper.Franchises)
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