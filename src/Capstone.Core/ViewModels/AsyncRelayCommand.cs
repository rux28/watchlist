using System.Windows.Input;

namespace Capstone.Core.ViewModels;

/// <summary>
/// A button whose work is async: saving, fetching from Jikan. ICommand.Execute returns void, so somebody has to
/// be <c>async void</c>, and an exception escaping an <c>async void</c> doesn't come back to whoever clicked: it
/// is rethrown on the UI thread and takes the app down. So the work handed in here catches its own errors,
/// and this class only does the other job: it greys itself out while the work runs, so a second click can't start
/// a second save on top of the first.
/// </summary>
public sealed class AsyncRelayCommand(Func<Task> run, Func<bool>? can = null) : ICommand
{
    private bool _running;

    public event EventHandler? CanExecuteChanged;

    public bool CanExecute(object? parameter) => !_running && (can?.Invoke() ?? true);

    public async void Execute(object? parameter) => await ExecuteAsync();

    /// <summary>The same as clicking, but awaitable: what a test calls.</summary>
    public async Task ExecuteAsync()
    {
        if (!CanExecute(null)) return;

        _running = true;
        RaiseCanExecuteChanged();
        try
        {
            await run();
        }
        finally
        {
            _running = false;
            RaiseCanExecuteChanged();
        }
    }

    public void RaiseCanExecuteChanged() => CanExecuteChanged?.Invoke(this, EventArgs.Empty);
}
