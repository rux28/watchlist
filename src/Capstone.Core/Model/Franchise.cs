namespace Capstone.Core.Model;

/// <summary>
/// The parent: The Lord of the Rings, Studio Ghibli, Marvel. It is not a title and never goes in the store,
/// but it can describe itself too.
/// </summary>
public sealed class Franchise : IDescribable
{
    private readonly string _name = "";
    private string? _studio;
    private readonly List<Title> _titles = [];

    public required string Name
    {
        get => _name;
        init => _name = string.IsNullOrWhiteSpace(value)
            ? throw new ArgumentException("A franchise needs a name.", nameof(Name))
            : value.Trim();
    }

    /// <summary>Who makes it. Null means "not recorded".</summary>
    public string? Studio
    {
        get => _studio;
        set => _studio = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    // Read-only view: titles join and leave through Title.JoinFranchise, so both sides stay in step.
    public IReadOnlyList<Title> Titles => _titles;

    internal void Attach(Title title) => _titles.Add(title);

    internal void Detach(Title title) => _titles.Remove(title);

    public string Describe()
    {
        var studio = Studio is null ? "" : $" ({Studio})";
        return $"{Name}{studio} · {Titles.Count} title(s)";
    }

    public override string ToString() => Describe();
}
