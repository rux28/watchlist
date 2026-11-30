using System.Windows.Input;

namespace Capstone.Core.ViewModels;

/// <summary>
/// A button, as an object: what to do when clicked, and whether it can be clicked right now.
/// ICommand lives in System.ObjectModel, not in a UI framework, so Core can have it without knowing about windows.
/// </summary>
public sealed class RelayCommand(Action<object?> run, Func<object?, bool>? can = null) : ICommand
{
    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => can?.Invoke(parameter) ?? true;

    public void Execute(object? parameter)
    {
        if (CanExecute(parameter))
            run(parameter);
    }

    /// <summary>The button only asks CanExecute again when it is told to. This tells it.</summary>
    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}