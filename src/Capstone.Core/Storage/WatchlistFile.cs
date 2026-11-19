using System.Text.Json;
using Capstone.Core.Json;
using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Storage;

/// <summary>
/// The watchlist on disk: one JSON array, one <see cref="TitleDto"/> row per title, in store order.
/// <para>
/// Rows, not the store. Handing the Watchlist itself to JsonSerializer writes what IItem declares (an Id and a
/// display name) and nothing else, and reading it back fails: IItem and Title are abstract, so there is nothing
/// it could build. A row is a plain record with a field for everything, including which kind the title is.
/// </para>
/// </summary>
public static class WatchlistFile
{
    // Same names and enum spelling as TitleMapper, indented so a person can read the file.
    private static readonly JsonSerializerOptions Options = new(TitleMapper.Options) { WriteIndented = true };

    /// <summary>
    /// Writes every title in <paramref name="store"/> to <paramref name="path"/>, replacing what was there.
    /// Creates the folder if it's missing. Only titles can be saved; anything else is refused before the file is touched.
    /// </summary>
    public static async Task SaveAsync(IItemStore store, string path)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // The snapshot: All() copies, and the rows are made now, so changes after this line don't reach the file.
        var rows = store.All().Select(ToRow).ToList();

        var folder = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(folder))
            Directory.CreateDirectory(folder); // does nothing if it's already there

        // File.Create truncates: saving two items over three leaves two, not two and a leftover tail.
        await using var stream = File.Create(path);
        await JsonSerializer.SerializeAsync(stream, rows, Options);
    }

    /// <summary>
    /// A fresh <see cref="Watchlist"/> holding what was saved at <paramref name="path"/>, in the same order.
    /// No file is an empty list. A file that is there but can't be read as a watchlist is an
    /// <see cref="InvalidDataException"/>, never an empty list.
    /// </summary>
    public static async Task<Watchlist> LoadAsync(string path)
    {
        var titles = await ReadAsync(path);

        var watchlist = new Watchlist();
        foreach (var title in titles)
            watchlist.Add(title);
        return watchlist;
    }

    /// <summary>
    /// The titles saved at <paramref name="path"/>, without putting them anywhere. For a caller that already has a
    /// store with subscribers on it, and wants them to hear every title arrive.
    /// </summary>
    public static async Task<IReadOnlyList<Title>> ReadAsync(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);

        // Nothing saved yet: the first run. False for a missing folder too, so one check covers both.
        if (!File.Exists(path))
            return [];

        List<TitleDto?>? rows;
        await using (var stream = File.OpenRead(path))
        {
            try
            {
                rows = await JsonSerializer.DeserializeAsync<List<TitleDto?>>(stream, Options);
            }
            catch (JsonException ex)
            {
                // Only JsonException: that is "the file is wrong". A disk error is a different problem and stays one.
                throw new InvalidDataException(
                    $"{Path.GetFileName(path)} is not a saved watchlist ({ex.Message}). It was left as it is.", ex);
            }
        }

        // The literal `null` is valid JSON, and still not a watchlist.
        if (rows is null)
            throw new InvalidDataException($"{Path.GetFileName(path)} holds null, not a list of titles.");

        // One mapper per read, so franchises are shared within this file and not with any earlier load.
        var mapper = new TitleMapper();
        var titles = new List<Title>(rows.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);
        for (var i = 0; i < rows.Count; i++)
        {
            // A bad row is a bad file. Skipping it would quietly lose a title, and the next save would make that permanent.
            var title = (rows[i] is { } row ? mapper.FromDto(row) : null)
                        ?? throw new InvalidDataException(
                            $"Entry {i + 1} of {Path.GetFileName(path)} is not a valid title.");

            if (!ids.Add(title.Id))
                throw new InvalidDataException(
                    $"{Path.GetFileName(path)} has the Id '{title.Id}' twice (entry {i + 1}).");

            titles.Add(title);
        }

        return titles;
    }

    private static TitleDto ToRow(IItem item) => item is Title title
        ? TitleMapper.ToDto(title)
        : throw new ArgumentException(
            $"Only titles can be saved; '{item.DisplayName}' is a {item.GetType().Name}.", nameof(item));
}