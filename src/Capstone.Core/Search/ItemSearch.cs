using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Search;

/// <summary>Searches a store with the course's <see cref="SearchMatcher"/> rules.</summary>
public static class ItemSearch
{
    /// <summary>
    /// Items whose display name matches, in store order. A title also matches on its genres and its franchise,
    /// so "ghibli fantasy" finds Spirited Away even though neither word is in its name.
    /// </summary>
    public static IReadOnlyList<IItem> Find(IItemStore store, string query, SearchMatcher? matcher = null)
    {
        ArgumentNullException.ThrowIfNull(store);
        matcher ??= SearchMatcher.Create();
        return [.. store.All().Where(item => matcher.Matches(SearchText(item), query))];
    }

    private static string SearchText(IItem item) => item switch
    {
        Title t => $"{t.DisplayName} {string.Join(" ", t.Genres)} {t.Franchise?.Name}",
        _ => item.DisplayName,
    };
}