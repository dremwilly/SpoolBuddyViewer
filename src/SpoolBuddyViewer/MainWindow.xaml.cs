using System.Windows;
using SpoolBuddyViewer.ViewModels;

namespace SpoolBuddyViewer;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void OnAbout(object sender, RoutedEventArgs e) =>
        new AboutWindow { Owner = this }.ShowDialog();

    private void OnExit(object sender, RoutedEventArgs e) => Close();

    private void OnDragOver(object sender, DragEventArgs e)
    {
        e.Effects = GetDroppedCsv(e) is not null ? DragDropEffects.Copy : DragDropEffects.None;
        e.Handled = true;
    }

    private void OnDrop(object sender, DragEventArgs e)
    {
        if (GetDroppedCsv(e) is { } path && DataContext is MainViewModel vm)
        {
            vm.LoadFile(path);
        }
    }

    private static string? GetDroppedCsv(DragEventArgs e) =>
        e.Data.GetData(DataFormats.FileDrop) is string[] { Length: > 0 } files &&
        files[0].EndsWith(".csv", StringComparison.OrdinalIgnoreCase)
            ? files[0]
            : null;
}
