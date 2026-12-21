using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using SpoolBuddyViewer.Localization;
using SpoolBuddyViewer.Models;
using SpoolBuddyViewer.Services;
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

    private void OnCanPrint(object sender, CanExecuteRoutedEventArgs e)
    {
        e.CanExecute = DataContext is MainViewModel vm && !vm.FilteredFilaments.IsEmpty;
        e.Handled = true;
    }

    private void OnPrint(object sender, ExecutedRoutedEventArgs e)
    {
        if (CreatePrintJob() is { } job)
        {
            TryPrint(this, job);
        }
    }

    private void OnPrintPreview(object sender, ExecutedRoutedEventArgs e)
    {
        if (CreatePrintJob() is not { } job)
        {
            return;
        }
        try
        {
            new PrintPreviewWindow(job) { Owner = this }.ShowDialog();
        }
        catch (Exception ex)
        {
            ShowPrintError(this, ex);
        }
    }

    /// <summary>Shows the print dialog and prints. Returns true if the job was sent to the printer.</summary>
    internal static bool TryPrint(Window owner, PrintJob job)
    {
        try
        {
            return FilamentListPrinter.Print(job);
        }
        catch (Exception ex)
        {
            ShowPrintError(owner, ex);
            return false;
        }
    }

    private static void ShowPrintError(Window owner, Exception ex)
    {
        var t = TranslationSource.Instance;
        MessageBox.Show(owner, t.Format("PrintErrorMessage", ex.Message), t["PrintErrorTitle"],
            MessageBoxButton.OK, MessageBoxImage.Error);
    }

    /// <summary>
    /// Collects exactly what the table shows: the filtered rows in the current sort order,
    /// and the visible columns in their current order.
    /// </summary>
    private PrintJob? CreatePrintJob()
    {
        if (DataContext is not MainViewModel vm)
        {
            return null;
        }

        var items = vm.FilteredFilaments.Cast<Filament>().ToList();
        if (items.Count == 0)
        {
            return null;
        }

        var t = TranslationSource.Instance;
        var gridColumns = FilamentGrid.Columns
            .Where(c => c.Visibility == Visibility.Visible)
            .OrderBy(c => c.DisplayIndex)
            .ToList();
        var columns = gridColumns
            .Select(c => CreatePrintColumn(c, t))
            .OfType<PrintColumn>()
            .ToList();

        var lines = new List<string>();
        if (vm.CurrentFile is { } file)
        {
            lines.Add(t.Format("PrintFile", Path.GetFileName(file)));
        }
        lines.Add(t.Format("PrintFilter", vm.FilterSummary));
        if (vm.FilteredFilaments.SortDescriptions.FirstOrDefault() is { PropertyName: { Length: > 0 } sortPath } sort &&
            gridColumns.FirstOrDefault(c => c.SortMemberPath == sortPath)?.Header is string sortHeader &&
            sortHeader.Length > 0)
        {
            var direction = sort.Direction == ListSortDirection.Ascending ? t["PrintAscending"] : t["PrintDescending"];
            lines.Add(t.Format("PrintSortedBy", $"{sortHeader} ({direction})"));
        }
        lines.Add(vm.StatusText);

        return new PrintJob(items, columns, t["PrintTitle"], lines, t["PrintJobName"]);
    }

    /// <summary>Maps a table column (identified by its SortMemberPath) to its printed form.</summary>
    private static PrintColumn? CreatePrintColumn(DataGridColumn column, TranslationSource t)
    {
        var header = column.Header as string ?? "";
        var culture = t.Culture;
        return column.SortMemberPath switch
        {
            nameof(Filament.ColorHex) => new PrintColumn("", PrintColumnKind.ColorSwatch, 26, _ => ""),
            nameof(Filament.Name) => new PrintColumn(header, PrintColumnKind.Text, 2.2, f => f.Name),
            nameof(Filament.Polymer) => new PrintColumn(header, PrintColumnKind.Text, 1.1, f => f.MaterialDisplay),
            nameof(Filament.ColorName) => new PrintColumn(header, PrintColumnKind.Text, 1.1, f => f.ColorName),
            nameof(Filament.Brand) => new PrintColumn(header, PrintColumnKind.Text, 1.1, f => f.Brand),
            nameof(Filament.RemainingWeightG) => new PrintColumn(header, PrintColumnKind.Number, 68,
                f => f.RemainingWeightG?.ToString("0.#", culture) ?? ""),
            nameof(Filament.RemainingPercent) => new PrintColumn(header, PrintColumnKind.Number, 48,
                f => f.RemainingPercent is { } p ? p.ToString("0", culture) + " %" : ""),
            nameof(Filament.StorageLocation) => new PrintColumn(header, PrintColumnKind.Text, 1.0, f => f.StorageLocation),
            _ => null,
        };
    }
}
