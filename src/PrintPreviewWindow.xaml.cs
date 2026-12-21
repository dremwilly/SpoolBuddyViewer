using System.Windows;
using System.Windows.Input;
using SpoolBuddyViewer.Services;

namespace SpoolBuddyViewer;

/// <summary>Shows the printed filament list page by page; prints it with the toolbar button or Ctrl+P.</summary>
public partial class PrintPreviewWindow : Window
{
    private readonly PrintJob _job;

    public PrintPreviewWindow(PrintJob job)
    {
        InitializeComponent();
        _job = job;
        Viewer.Document = FilamentListPrinter.CreatePreviewDocument(job);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        // The page text is drawn as graphics, so the viewer's search box would never find anything.
        if (Viewer.Template?.FindName("PART_FindToolBarHost", Viewer) is FrameworkElement findBar)
        {
            findBar.Visibility = Visibility.Collapsed;
        }
        // The toolbar's Copy button (next to Print) has nothing to copy either: hide it.
        foreach (var button in FindVisualChildren<System.Windows.Controls.Primitives.ButtonBase>(Viewer))
        {
            if (button.Command == ApplicationCommands.Copy)
            {
                button.Visibility = Visibility.Collapsed;
            }
        }
        Viewer.FitToMaxPagesAcross(1);
    }

    private static IEnumerable<T> FindVisualChildren<T>(DependencyObject parent) where T : DependencyObject
    {
        for (var i = 0; i < System.Windows.Media.VisualTreeHelper.GetChildrenCount(parent); i++)
        {
            var child = System.Windows.Media.VisualTreeHelper.GetChild(parent, i);
            if (child is T match)
            {
                yield return match;
            }
            foreach (var descendant in FindVisualChildren<T>(child))
            {
                yield return descendant;
            }
        }
    }

    private void OnPrint(object sender, ExecutedRoutedEventArgs e)
    {
        e.Handled = true;
        if (MainWindow.TryPrint(this, _job))
        {
            Close();
        }
    }

    private void OnClose(object sender, ExecutedRoutedEventArgs e) => Close();

    /// <summary>Suppresses the DocumentViewer's built-in context menu (Copy, Find).</summary>
    private void OnViewerContextMenuOpening(object sender, System.Windows.Controls.ContextMenuEventArgs e) => e.Handled = true;

    private void OnDisabledCanExecute(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = false;
        e.Handled = true;
    }

    private void OnDisabledExecuted(object sender, ExecutedRoutedEventArgs e) => e.Handled = true;
}
