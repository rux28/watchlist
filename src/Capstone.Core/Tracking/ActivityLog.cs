using SharpQuest.Contracts;

namespace Capstone.Core.Tracking;

/// <summary>
/// Subscriber two: history. It doesn't care how long anything is, only what happened and in which order.
/// Neither it nor <see cref="HoursLeftCounter"/> knows the other exists, and the store knows neither.
/// </summary>
public sealed class ActivityLog
{
    private readonly List<string> _lines = [];

    /// <summary>A snapshot, oldest first.</summary>
    public IReadOnlyList<string> Lines => _lines.ToArray();

    public void OnItemAdded(IItem item) => _lines.Add($"added {item.DisplayName} [{item.Id}]");
}
