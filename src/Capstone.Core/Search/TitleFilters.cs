using Capstone.Core.Model;
using SharpQuest.Contracts;

namespace Capstone.Core.Search;

/// <summary>Rules to hand to <c>Keep</c>. Each one is a function that makes a function.</summary>
public static class TitleFilters
{
    /// <summary>
    /// A rule for one status. The lambda is a closure: it remembers <paramref name="status"/> after this
    /// method has returned, and each call makes a separate rule with a status of its own.
    /// </summary>
    public static Func<IItem, bool> WithStatus(Status status) =>
        item => item is Title title && title.Status == status;
}
