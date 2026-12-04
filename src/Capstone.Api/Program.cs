using Capstone.Api;
using Capstone.Core.Storage;
using SharpQuest.Contracts;

// Lab 10: the watchlist over HTTP.
// dotnet user-secrets set "Capstone:ApiKey" "…" --project src/Capstone.Api
// dotnet run --project src/Capstone.Api --launch-profile http   → GET http://localhost:5080/items

var builder = WebApplication.CreateBuilder(args);
var wiring = new Lab10Wiring();
wiring.AddServices(builder.Services);

var app = builder.Build();
wiring.MapEndpoints(app);

// Start with the same titles the console app has, so there is something to see.
var store = app.Services.GetRequiredService<IItemStore>();
var seed = Path.Combine(AppContext.BaseDirectory, "data", "watchlist.json");
if (File.Exists(seed))
    foreach (var title in await WatchlistFile.ReadAsync(seed))
        store.Add(title);

await app.RunAsync();