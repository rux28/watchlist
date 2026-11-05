using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Tracking;

/// <summary>
/// Subscriber one: arithmetic. Keeps a running total of the time the list will take, one added title at a time.
/// It only hears adds, so the total is what was left when each title arrived: a later status change or a
/// removal doesn't reach it.
/// </summary>
public sealed class HoursLeftCounter
{
    public int MinutesLeft { get; private set; }

    public double HoursLeft => MinutesLeft / 60.0;

    /// <summary>Titles left out of the total because nobody knows how long they are, such as a series still airing.</summary>
    public int UnknownTitles { get; private set; }

    public void OnItemAdded(IItem item)
    {
        if (item is Title { MinutesLeft: { } minutes })
            MinutesLeft += minutes;
        else
            UnknownTitles++;
    }
}
