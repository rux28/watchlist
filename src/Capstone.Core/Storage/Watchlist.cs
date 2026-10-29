using System.Collections;
using SharpQuest.Contracts;

namespace Capstone.Core.Storage;

/// <summary>
/// The store. A list keeps insertion order; a dictionary makes lookups fast.
/// Both have to agree, so every change goes through Add and Remove.
/// It is also a collection: foreach over it, index it by position or by id.
/// </summary>
public sealed class Watchlist : IItemStore, IEnumerable<IItem>
{
    private readonly List<IItem> _ordered = [];
    private readonly Dictionary<string, IItem> _byId = new(StringComparer.Ordinal);

    public int Count => _ordered.Count;

    /// <summary>The item at this position, in the order items were added. Out of range throws.</summary>
    public IItem this[int index]
    {
        get
        {
            ArgumentOutOfRangeException.ThrowIfNegative(index);
            ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, _ordered.Count);
            return _ordered[index];
        }
    }

    /// <summary>The item with this Id, or null if there is none — same answer as <see cref="FindById"/>.</summary>
    public IItem? this[string id] => FindById(id);

    public void Add(IItem item)
    {
        ArgumentNullException.ThrowIfNull(item);

        if (!_byId.TryAdd(item.Id, item))
            throw new ArgumentException($"A title with Id '{item.Id}' is already on the watchlist.", nameof(item));

        _ordered.Add(item);
    }

    public IItem? FindById(string id) => _byId.GetValueOrDefault(id);

    // ToArray copies, so callers get a snapshot rather than a live view of _ordered.
    public IReadOnlyList<IItem> All() => _ordered.ToArray();

    public bool Remove(string id)
    {
        if (!_byId.Remove(id, out var item))
            return false;

        _ordered.Remove(item);
        return true;
    }

    /// <summary>
    /// Items whose DisplayName contains <paramref name="text"/>, ignoring case, in store order.
    /// Lazy: nothing is checked until somebody enumerates, so it sees the store as it is then.
    /// </summary>
    public IEnumerable<IItem> Matching(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        return MatchingIterator(text);
    }

    // Split from Matching so the null check runs on the call, not on the first MoveNext.
    private IEnumerable<IItem> MatchingIterator(string text)
    {
        foreach (var item in this)
        {
            if (item.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase))
                yield return item;
        }
    }

    public IEnumerator<IItem> GetEnumerator()
    {
        for (var i = 0; i < _ordered.Count; i++)
            yield return _ordered[i];
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
