namespace Capstone.Core.Collections;

/// <summary>
/// A bounded "recently seen" list: newest first, never more than <see cref="Capacity"/> values,
/// and pushing a value already in there moves it to the front instead of storing it twice.
/// </summary>
public sealed class RecentlySeen<T>
{
    private readonly LinkedList<T> _values = new();
    private readonly IEqualityComparer<T> _comparer;

    public RecentlySeen(int capacity, IEqualityComparer<T>? comparer = null)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
        _comparer = comparer ?? EqualityComparer<T>.Default;
    }

    public int Capacity { get; }

    public int Count => _values.Count;

    public void Push(T value)
    {
        var existing = Find(value);
        if (existing is not null)
            _values.Remove(existing);
        else if (_values.Count == Capacity)
            _values.RemoveLast();

        _values.AddFirst(value);
    }

    /// <summary>A snapshot, newest first.</summary>
    public IReadOnlyList<T> ToList() => [.. _values];

    private LinkedListNode<T>? Find(T value)
    {
        for (var node = _values.First; node is not null; node = node.Next)
        {
            if (_comparer.Equals(node.Value, value))
                return node;
        }

        return null;
    }
}