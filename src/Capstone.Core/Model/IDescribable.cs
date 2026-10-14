namespace Capstone.Core.Model;

/// <summary>
/// Anything that can describe itself in one line: a title, a franchise. Two very different types,
/// one shared capability. Our own interface: the contracts don't count.
/// </summary>
public interface IDescribable
{
    string Describe();
}
