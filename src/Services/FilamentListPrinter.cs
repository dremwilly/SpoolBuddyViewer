using System.Globalization;
using System.Printing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Markup;
using System.Windows.Media;
using SpoolBuddyViewer.Localization;
using SpoolBuddyViewer.Models;

namespace SpoolBuddyViewer.Services;

public enum PrintColumnKind
{
    /// <summary>Colored square from <see cref="Filament.ColorHex"/>.</summary>
    ColorSwatch,

    /// <summary>Left-aligned text; shares the free page width with the other text columns.</summary>
    Text,

    /// <summary>Right-aligned value with a fixed width.</summary>
    Number,
}

/// <summary>One printed column. Width is a star weight for Text columns and a width in DIP (1/96 inch) otherwise.</summary>
public sealed record PrintColumn(string Header, PrintColumnKind Kind, double Width, Func<Filament, string> GetText);

/// <summary>Everything that is printed: rows, columns, title and info lines for the first page.</summary>
public sealed record PrintJob(
    IReadOnlyList<Filament> Items,
    IReadOnlyList<PrintColumn> Columns,
    string Title,
    IReadOnlyList<string> InfoLines,
    string JobName);

/// <summary>
/// Prints the filament list as a table in portrait format.
/// XPS printers get the vector document; all other printers get each page as a bitmap through GDI
/// (see FilamentListPrinter.Gdi.cs), because some classic drivers print WPF output as blank pages.
/// </summary>
public static partial class FilamentListPrinter
{
    private const double MinMargin = 48; // 0.5 inch

    /// <summary>
    /// Paper size used only when no printer reports one: Letter in regions that do not use the
    /// metric system (e.g. USA), A4 everywhere else. Follows the Windows region setting.
    /// </summary>
    private static Size FallbackPageSize
    {
        get
        {
            try
            {
                if (!RegionInfo.CurrentRegion.IsMetric)
                {
                    return new Size(8.5 * 96, 11 * 96); // Letter
                }
            }
            catch (Exception)
            {
            }
            return new Size(210 / 25.4 * 96, 297 / 25.4 * 96); // A4
        }
    }

    /// <summary>
    /// Builds the document for the preview, using the paper size from the printing preferences
    /// of the Windows default printer (see <see cref="FallbackPageSize"/> if there is none).
    /// </summary>
    public static FixedDocument CreatePreviewDocument(PrintJob job)
    {
        var pageSize = FallbackPageSize;
        try
        {
            // UserPrintTicket = what the user set under "Printing preferences" of the printer,
            // DefaultPrintTicket = the driver's defaults.
            using var queue = LocalPrintServer.GetDefaultPrintQueue();
            if ((queue.UserPrintTicket ?? queue.DefaultPrintTicket) is { } ticket)
            {
                pageSize = GetPortraitPageSize(ticket);
            }
        }
        catch (Exception)
        {
            // No printer installed or the spooler is not running: keep the fallback size.
        }
        return CreateDocument(job, pageSize, new Thickness(MinMargin));
    }

    /// <summary>Shows the print dialog and prints. Returns false if the user cancelled.</summary>
    public static bool Print(PrintJob job)
    {
        var dialog = new PrintDialog { UserPageRangeEnabled = false };
        dialog.PrintTicket.PageOrientation = PageOrientation.Portrait;
        if (dialog.ShowDialog() != true)
        {
            return false;
        }

        // Rendering the pages for classic printers takes a few seconds per page.
        System.Windows.Input.Mouse.OverrideCursor = System.Windows.Input.Cursors.Wait;
        try
        {
            PrintTo(job, dialog.PrintQueue, dialog.PrintTicket);
        }
        finally
        {
            System.Windows.Input.Mouse.OverrideCursor = null;
        }
        return true;
    }

    /// <summary>
    /// Prints to the given queue without a dialog. XPS-based drivers get the vector document,
    /// all other drivers the GDI bitmap route.
    /// </summary>
    internal static void PrintTo(PrintJob job, PrintQueue queue, PrintTicket ticket)
    {
        // The list is always printed in portrait format. Let the printer driver check the
        // changed settings, so it never gets a combination it cannot handle.
        ticket.PageOrientation = PageOrientation.Portrait;
        try
        {
            var baseTicket = queue.UserPrintTicket ?? queue.DefaultPrintTicket;
            ticket = queue.MergeAndValidatePrintTicket(baseTicket, ticket).ValidatedPrintTicket;
        }
        catch (Exception)
        {
            // Keep the dialog's ticket if the driver cannot validate.
        }

        if (!IsXpsQueue(queue))
        {
            PrintWithGdi(job, queue, ticket);
            return;
        }

        Rect? area = null;
        try
        {
            if (queue.GetPrintCapabilities(ticket).PageImageableArea is { } a)
            {
                area = new Rect(a.OriginWidth, a.OriginHeight, a.ExtentWidth, a.ExtentHeight);
            }
        }
        catch (Exception)
        {
        }

        var pageSize = GetPortraitPageSize(ticket);
        var document = CreateDocument(job, pageSize, GetMargins(pageSize, area));
        var writer = PrintQueue.CreateXpsDocumentWriter(queue);
        writer.Write(document.DocumentPaginator, ticket);
    }

    /// <summary>
    /// True for printers with an XPS driver (v4 drivers, Microsoft Print to PDF, XPS Document Writer).
    /// Classic GDI drivers only get WPF output after a conversion that some of them print blank.
    /// </summary>
    private static bool IsXpsQueue(PrintQueue queue)
    {
        try
        {
            return queue.IsXpsDevice;
        }
        catch (Exception)
        {
            // Unknown: the bitmap route works with every driver.
            return false;
        }
    }

    private static Size GetPortraitPageSize(PrintTicket ticket)
    {
        if (ticket.PageMediaSize is not { Width: { } w and > 0, Height: { } h and > 0 })
        {
            return FallbackPageSize;
        }
        return w > h ? new Size(h, w) : new Size(w, h);
    }

    /// <summary>
    /// At least 0.5 inch, more if the printer cannot print that close to the edge.
    /// <paramref name="area"/> is the printable area of the page in DIP, if the driver reports it.
    /// </summary>
    private static Thickness GetMargins(Size pageSize, Rect? area)
    {
        if (area is not { Width: > 0, Height: > 0 } r)
        {
            return new Thickness(MinMargin);
        }

        // The capabilities may be reported for landscape; turn them to match the portrait page.
        double ox = r.X, oy = r.Y, ew = r.Width, eh = r.Height;
        if (ew > eh && pageSize.Height > pageSize.Width)
        {
            (ox, oy) = (oy, ox);
            (ew, eh) = (eh, ew);
        }

        const double gap = 6;
        return new Thickness(
            Math.Max(MinMargin, ox + gap),
            Math.Max(MinMargin, oy + gap),
            Math.Max(MinMargin, pageSize.Width - ox - ew + gap),
            Math.Max(MinMargin, pageSize.Height - oy - eh + gap));
    }

    private static FixedDocument CreateDocument(PrintJob job, Size pageSize, Thickness margins)
    {
        var layout = new TableLayout(job, pageSize, margins, TranslationSource.Instance);
        var document = new FixedDocument();
        document.DocumentPaginator.PageSize = pageSize;

        for (var i = 0; i < layout.PageCount; i++)
        {
            var page = new FixedPage
            {
                Width = pageSize.Width,
                Height = pageSize.Height,
                Background = Brushes.White,
            };
            page.Children.Add(new PageElement(layout, i) { Width = pageSize.Width, Height = pageSize.Height });
            page.Measure(pageSize);
            page.Arrange(new Rect(pageSize));
            page.UpdateLayout();

            var content = new PageContent();
            ((IAddChild)content).AddChild(page);
            document.Pages.Add(content);
        }
        return document;
    }

    /// <summary>Draws one page of the table.</summary>
    private sealed class PageElement(TableLayout layout, int pageNumber) : FrameworkElement
    {
        protected override void OnRender(DrawingContext dc) => layout.Render(dc, pageNumber);
    }

    private sealed class TableLayout
    {
        private const double FontSize = 11.5;
        private const double RowHeight = 19;
        private const double HeaderRowHeight = 22;
        private const double CellPadding = 4;
        private const double FooterHeight = 22;
        private const double SwatchSize = 13;

        private static readonly Typeface Regular = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        private static readonly Typeface Bold = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
        private static readonly Brush TextBrush = Freeze(new SolidColorBrush(Color.FromRgb(0x20, 0x20, 0x20)));
        private static readonly Brush GrayText = Freeze(new SolidColorBrush(Color.FromRgb(0x60, 0x60, 0x60)));
        private static readonly Brush StripeBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF2)));
        private static readonly Brush HeaderBrush = Freeze(new SolidColorBrush(Color.FromRgb(0xE4, 0xE4, 0xE4)));
        private static readonly Pen HeaderLine = Freeze(new Pen(Brushes.Black, 0.8));
        private static readonly Pen RowLine = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0xD8, 0xD8, 0xD8))), 0.5));
        private static readonly Pen SwatchBorder = Freeze(new Pen(Freeze(new SolidColorBrush(Color.FromRgb(0x70, 0x70, 0x70))), 0.6));

        private readonly PrintJob _job;
        private readonly Size _pageSize;
        private readonly Thickness _margins;
        private readonly TranslationSource _texts;
        private readonly CultureInfo _culture;
        private readonly string _printedAt;
        private readonly double[] _columnWidths;
        private readonly List<int> _pageStarts = [];

        public TableLayout(PrintJob job, Size pageSize, Thickness margins, TranslationSource texts)
        {
            _job = job;
            _pageSize = pageSize;
            _margins = margins;
            _texts = texts;
            _culture = texts.Culture;
            _printedAt = texts.Format("PrintDate", DateTime.Now.ToString("g", _culture));
            _columnWidths = CalculateColumnWidths();

            var index = 0;
            do
            {
                _pageStarts.Add(index);
                index += RowsPerPage(_pageStarts.Count == 1);
            }
            while (index < job.Items.Count);
        }

        public int PageCount => _pageStarts.Count;

        private double Left => _margins.Left;

        private double ContentWidth => Math.Max(50, _pageSize.Width - _margins.Left - _margins.Right);

        private double TitleBlockHeight(bool firstPage) =>
            firstPage ? 30 + _job.InfoLines.Count * 16 + 10 : 26;

        private int RowsPerPage(bool firstPage)
        {
            var available = _pageSize.Height - _margins.Top - _margins.Bottom
                            - TitleBlockHeight(firstPage) - HeaderRowHeight - FooterHeight;
            return Math.Max(1, (int)(available / RowHeight));
        }

        private double[] CalculateColumnWidths()
        {
            var columns = _job.Columns;
            var widths = new double[columns.Count];
            var fixedTotal = columns.Where(c => c.Kind != PrintColumnKind.Text).Sum(c => c.Width);
            var starTotal = columns.Where(c => c.Kind == PrintColumnKind.Text).Sum(c => c.Width);
            var free = Math.Max(0, ContentWidth - fixedTotal);
            for (var i = 0; i < columns.Count; i++)
            {
                var c = columns[i];
                widths[i] = c.Kind == PrintColumnKind.Text
                    ? (starTotal > 0 ? free * c.Width / starTotal : 0)
                    : c.Width;
            }

            // If the fixed columns alone are too wide (very narrow paper), scale everything down.
            var total = widths.Sum();
            if (total > ContentWidth && total > 0)
            {
                var factor = ContentWidth / total;
                for (var i = 0; i < widths.Length; i++)
                {
                    widths[i] *= factor;
                }
            }
            return widths;
        }

        public void Render(DrawingContext dc, int pageNumber)
        {
            var firstPage = pageNumber == 0;
            var y = _margins.Top;
            y = DrawTitleBlock(dc, y, firstPage);
            y = DrawHeaderRow(dc, y);

            var items = _job.Items;
            var start = _pageStarts[pageNumber];
            var end = Math.Min(items.Count, start + RowsPerPage(firstPage));
            for (var i = start; i < end; i++)
            {
                DrawRow(dc, items[i], y, (i - start) % 2 == 1);
                y += RowHeight;
            }

            DrawFooter(dc, pageNumber);
        }

        private double DrawTitleBlock(DrawingContext dc, double y, bool firstPage)
        {
            var title = Text(_job.Title, firstPage ? 18 : 13, Bold, TextBrush, ContentWidth * 0.65);
            dc.DrawText(title, new Point(Left, y));

            var date = Text(_printedAt, 10, Regular, GrayText, ContentWidth * 0.35, TextAlignment.Right);
            dc.DrawText(date, new Point(Left + ContentWidth * 0.65, y + (firstPage ? 6 : 2)));

            if (firstPage)
            {
                var lineY = y + 30;
                foreach (var line in _job.InfoLines)
                {
                    dc.DrawText(Text(line, 10.5, Regular, GrayText, ContentWidth), new Point(Left, lineY));
                    lineY += 16;
                }
            }
            return y + TitleBlockHeight(firstPage);
        }

        private double DrawHeaderRow(DrawingContext dc, double y)
        {
            dc.DrawRectangle(HeaderBrush, null, new Rect(Left, y, ContentWidth, HeaderRowHeight));
            var x = Left;
            for (var i = 0; i < _job.Columns.Count; i++)
            {
                var c = _job.Columns[i];
                var w = _columnWidths[i];
                if (w > 2 * CellPadding && c.Header.Length > 0)
                {
                    var align = c.Kind == PrintColumnKind.Number ? TextAlignment.Right : TextAlignment.Left;
                    var ft = Text(c.Header, FontSize, Bold, TextBrush, w - 2 * CellPadding, align);
                    dc.DrawText(ft, new Point(x + CellPadding, y + (HeaderRowHeight - ft.Height) / 2));
                }
                x += w;
            }
            y += HeaderRowHeight;
            dc.DrawLine(HeaderLine, new Point(Left, y), new Point(Left + ContentWidth, y));
            return y;
        }

        private void DrawRow(DrawingContext dc, Filament f, double y, bool striped)
        {
            if (striped)
            {
                dc.DrawRectangle(StripeBrush, null, new Rect(Left, y, ContentWidth, RowHeight));
            }

            var x = Left;
            for (var i = 0; i < _job.Columns.Count; i++)
            {
                var c = _job.Columns[i];
                var w = _columnWidths[i];
                if (c.Kind == PrintColumnKind.ColorSwatch)
                {
                    var size = Math.Min(SwatchSize, Math.Max(0, w - 2 * CellPadding));
                    var r = new Rect(x + (w - size) / 2, y + (RowHeight - size) / 2, size, size);
                    dc.DrawRectangle(ParseColor(f.ColorHex), SwatchBorder, r);
                }
                else if (w > 2 * CellPadding)
                {
                    var value = c.GetText(f);
                    if (value.Length > 0)
                    {
                        var align = c.Kind == PrintColumnKind.Number ? TextAlignment.Right : TextAlignment.Left;
                        var ft = Text(value, FontSize, Regular, TextBrush, w - 2 * CellPadding, align);
                        dc.DrawText(ft, new Point(x + CellPadding, y + (RowHeight - ft.Height) / 2));
                    }
                }
                x += w;
            }
            dc.DrawLine(RowLine, new Point(Left, y + RowHeight), new Point(Left + ContentWidth, y + RowHeight));
        }

        private void DrawFooter(DrawingContext dc, int pageNumber)
        {
            var text = _texts.Format("PrintPage", pageNumber + 1, PageCount);
            var ft = Text(text, 9.5, Regular, GrayText, ContentWidth, TextAlignment.Center);
            dc.DrawText(ft, new Point(Left, _pageSize.Height - _margins.Bottom - ft.Height));
        }

        private FormattedText Text(string text, double size, Typeface typeface, Brush brush, double maxWidth,
            TextAlignment alignment = TextAlignment.Left)
        {
            var ft = new FormattedText(text, _culture, FlowDirection.LeftToRight, typeface, size, brush, 1.0)
            {
                MaxLineCount = 1,
                Trimming = TextTrimming.CharacterEllipsis,
                TextAlignment = alignment,
            };
            if (maxWidth > 0)
            {
                ft.MaxTextWidth = maxWidth;
            }
            return ft;
        }

        private static Brush? ParseColor(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex))
            {
                return null;
            }
            try
            {
                // Opaque colors only: transparency forces many printer drivers to rasterize the page.
                var color = (Color)ColorConverter.ConvertFromString(hex.Trim());
                color.A = 255;
                return Freeze(new SolidColorBrush(color));
            }
            catch (Exception ex) when (ex is FormatException or NotSupportedException)
            {
                return null;
            }
        }

        private static T Freeze<T>(T freezable) where T : Freezable
        {
            freezable.Freeze();
            return freezable;
        }
    }
}
