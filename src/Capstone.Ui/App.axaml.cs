using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Capstone.Core.Storage;
using Capstone.Core.ViewModels;

namespace Capstone.Ui;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = new WatchlistViewModel(new Watchlist(), DataFile());

            // DataContext set once, here. Set again anywhere else and the window binds to a second, empty view model.
            var window = new MainWindow { DataContext = viewModel };

            // Lab 08's file, read without blocking the thread that draws the window. The window is already on screen;
            // the rows arrive through Lab 06's event as each title is added.
            window.Opened += async (_, _) => await viewModel.LoadAsync();

            desktop.MainWindow = window;
        }

        base.OnFrameworkInitializationCompleted();
    }

    // The same watchlist.json the console app uses: walk up from bin/ to the folder with Capstone.App.csproj.
    // Run from anywhere else, the copy next to the app is used (same rule as the console).
    private static string DataFile()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            var app = Path.Combine(dir.FullName, "src", "Capstone.App");
            if (File.Exists(Path.Combine(app, "Capstone.App.csproj")))
                return Path.Combine(app, "data", "watchlist.json");
        }

        return Path.Combine(AppContext.BaseDirectory, "data", "watchlist.json");
    }
}