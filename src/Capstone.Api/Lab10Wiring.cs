using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Capstone.Core.Json;
using Capstone.Core.Model;
using Capstone.Core.Storage;
using Capstone.Core.Wiring;
using Microsoft.AspNetCore.Http.HttpResults;
using SharpQuest.Contracts;

namespace Capstone.Api;

public sealed class Lab10Wiring : ILab10Wiring
{
    private readonly Lab02Wiring _lab02 = new();
    private readonly Lab04Wiring _lab04 = new();

    public IItemStore CreateStore() => _lab02.CreateStore();
    public IItem CreateSample(int seed) => _lab02.CreateSample(seed);
    public IItemMapper CreateMapper() => _lab02.CreateMapper();
    public IReadOnlyList<Type> KindTypes => _lab04.KindTypes;
    public IItem CreateOfKind(int kindIndex, int seed) => _lab04.CreateOfKind(kindIndex, seed);

    public void AddServices(IServiceCollection services)
    {
        // Singleton: one watchlist for the life of the app, shared by every request.
        services.AddSingleton<IItemStore, Watchlist>();

        // The mapper writes "Watching", not 2. The API has to agree, or the client can't read it back.
        services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        var items = endpoints.MapGroup(ApiConventions.ItemsRoute);

        // Reading is public.
        items.MapGet("/", GetAll);
        items.MapGet("/{id}", GetOne);

        // Changing needs the key.
        items.MapPost("/", Add).AddEndpointFilter(RequireKey);
        items.MapDelete("/{id}", Remove).AddEndpointFilter(RequireKey);
    }

    // Always the DTO on the wire, never the domain object: that is what keeps every field and the kind.
    private static Ok<TitleDto[]> GetAll(IItemStore store) =>
        TypedResults.Ok(store.All().OfType<Title>().Select(TitleMapper.ToDto).ToArray());

    private static Results<Ok<TitleDto>, NotFound> GetOne(string id, IItemStore store) =>
        store.FindById(id) is Title title
            ? TypedResults.Ok(TitleMapper.ToDto(title))
            : TypedResults.NotFound();

    private static Results<Created<TitleDto>, BadRequest<string>, Conflict<string>> Add(TitleDto? dto, IItemStore store)
    {
        if (dto is null || new TitleMapper().FromDto(dto) is not { } title)
            return TypedResults.BadRequest("That isn't a valid title.");

        // Checked first: the store throws on a duplicate, and an exception that escapes is a 500.
        if (store.FindById(title.Id) is not null)
            return TypedResults.Conflict($"There is already a title with id '{title.Id}'.");

        store.Add(title);
        return TypedResults.Created($"{ApiConventions.ItemsRoute}/{Uri.EscapeDataString(title.Id)}",
            TitleMapper.ToDto(title));
    }

    private static Results<NoContent, NotFound> Remove(string id, IItemStore store) =>
        store.Remove(id) ? TypedResults.NoContent() : TypedResults.NotFound();

    // The key comes from configuration (user secrets, environment), never from this file.
    private static async ValueTask<object?> RequireKey(EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var configured = http.RequestServices.GetRequiredService<IConfiguration>()[ApiConventions.ApiKeySetting];
        string? presented = http.Request.Headers[ApiConventions.ApiKeyHeader];

        return KeyMatches(configured, presented) ? await next(context) : TypedResults.Unauthorized();
    }

    // Fail closed: no key configured means nothing gets in, not everything.
    private static bool KeyMatches(string? configured, string? presented)
    {
        if (string.IsNullOrEmpty(configured) || presented is null) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(configured),
            Encoding.UTF8.GetBytes(presented));
    }
}