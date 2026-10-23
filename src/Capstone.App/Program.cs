using System.Text.Json;
using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Search;
using Capstone.Core.Storage;
using Capstone.Core.Web;

// Lab 02–04: load the watchlist from JSON, skip what's invalid, show what's left, search it.
// dotnet run --project src/Capstone.App                       → local file only
// dotnet run --project src/Capstone.App -- --search "ghibli"  → only the matches (name, genres, franchise)
// dotnet run --project src/Capstone.App -- --online           → also asks Jikan for one anime

var watchlist = new Watchlist();
var mapper = new TitleMapper();
var path = Path.Combine(AppContext.BaseDirectory, "data", "watchlist.json");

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