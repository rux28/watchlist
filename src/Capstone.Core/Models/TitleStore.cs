using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public class TitleStore : IItemStore
{
    public int Count { get; }
    public List<IItem> Items { get; } = new List<IItem>();
    public void Add(IItem item)
    {
        Items.Add(item);
    }

    public IItem? FindById(string id)
    {
        return Items.Find(i => i.Id == id);
    }

    public IReadOnlyList<IItem> All()
    {
        return Items;
    }

    public bool Remove(string id)
    {
        return Items.RemoveAll(i => i.Id == id) > 0;
    }
}