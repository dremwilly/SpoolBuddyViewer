using System.Windows;
using SpoolBuddyViewer.Localization;
using SpoolBuddyViewer.Services;
using SpoolBuddyViewer.ViewModels;

namespace SpoolBuddyViewer;

public partial class App : Application
{
    protected override void OnExit(ExitEventArgs e)
    {
        base.OnExit(e);

        // The Windows print dialog leaves a foreground thread behind, which would keep the process
        // running invisibly after the last window is closed. End the process explicitly.
        Environment.Exit(e.ApplicationExitCode);
    }

    private void OnStartup(object sender, StartupEventArgs e)
    {
        var settings = SettingsService.Load();
        TranslationSource.Instance.SetLanguage(settings.Language);

        var viewModel = new MainViewModel(settings);
        var window = new MainWindow { DataContext = viewModel };
        window.Show();

        // A file passed on the command line (e.g. "Open with...") wins over the last opened file.
        var startFile = e.Args.FirstOrDefault() ?? settings.LastFile;
        if (!string.IsNullOrWhiteSpace(startFile) && File.Exists(startFile))
        {
            viewModel.LoadFile(startFile);
        }
    }
}
