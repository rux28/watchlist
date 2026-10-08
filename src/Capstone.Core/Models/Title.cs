using SharpQuest.Contracts;

namespace Capstone.Core.Models;

public class Title : IItem
{
    public Title(string id, string displayName, string franchise, Progress progress, Status status)
    {
        Id = id;
        DisplayName = displayName;
        Franchise = franchise;
        Progress = progress;
        Status = status;
    }

    public string Id { get; }
    public string DisplayName { get; }
    public string Franchise { get; }
    public Progress Progress { get; }
    public Status Status { get; }
    
}

public enum Status
{
    Planned, Watching, Finished, Dropped    
}

public record Progress()
{
    public double Seen;
    public double Total;
}