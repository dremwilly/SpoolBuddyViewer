using System.Drawing.Printing;
using System.Printing;
using System.Printing.Interop;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using SpoolBuddyViewer.Localization;
using Gdi = System.Drawing;
using GdiImaging = System.Drawing.Imaging;

namespace SpoolBuddyViewer.Services;

/// <summary>
/// GDI route for classic (non-XPS) printer drivers: every page is rendered to a bitmap and printed
/// with System.Drawing.Printing. Some drivers turn the converted WPF output into blank pages;
/// a plain bitmap prints on all of them.
/// </summary>
public static partial class FilamentListPrinter
{
    private const double BitmapDpi = 300;

    private static void PrintWithGdi(PrintJob job, PrintQueue queue, PrintTicket ticket)
    {
        using var document = new PrintDocument
        {
            DocumentName = job.JobName,
            OriginAtMargins = false,
        };
        document.PrinterSettings.PrinterName = queue.FullName;
        if (!document.PrinterSettings.IsValid)
        {
            throw new InvalidOperationException(queue.FullName);
        }

        // Take over what the user chose in the print dialog (paper, tray, color, duplex, copies).
        ApplyTicket(document, queue, ticket);
        document.DefaultPageSettings.Landscape = false;
        if (ticket.CopyCount is > 0 and var copies)
        {
            document.PrinterSettings.Copies = (short)Math.Min(copies, short.MaxValue);
        }

        // Lay out the table for the printer's paper. GDI sizes are in 1/100 inch, WPF sizes in 1/96 inch.
        var settings = document.DefaultPageSettings;
        var bounds = settings.Bounds;
        var pageSize = bounds.Width > bounds.Height
            ? new Size(bounds.Height * 0.96, bounds.Width * 0.96)
            : new Size(bounds.Width * 0.96, bounds.Height * 0.96);
        Rect? printable = null;
        var area = settings.PrintableArea;
        if (area.Width > 0 && area.Height > 0)
        {
            printable = new Rect(area.X * 0.96, area.Y * 0.96, area.Width * 0.96, area.Height * 0.96);
        }
        var layout = new TableLayout(job, pageSize, GetMargins(pageSize, printable), TranslationSource.Instance);

        var pageNumber = 0;
        document.BeginPrint += (_, _) => pageNumber = 0;
        document.PrintPage += (_, e) =>
        {
            using (var bitmap = RenderPageBitmap(layout, pageNumber, pageSize))
            {
                var g = e.Graphics!;
                g.PageUnit = Gdi.GraphicsUnit.Display; // 1/100 inch on printers
                g.InterpolationMode = Gdi.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = Gdi.Drawing2D.PixelOffsetMode.HighQuality;

                // With OriginAtMargins = false the origin is the corner of the printable area.
                // Move it back to the paper corner, so the layout's own margins stay exact.
                var page = e.PageBounds;
                g.DrawImage(bitmap, new Gdi.RectangleF(
                    -e.PageSettings.HardMarginX, -e.PageSettings.HardMarginY, page.Width, page.Height));
            }
            pageNumber++;
            e.HasMorePages = pageNumber < layout.PageCount;
        };
        document.Print();
    }

    /// <summary>Copies the print ticket into the GDI settings as a DEVMODE. Keeps the driver defaults if that fails.</summary>
    private static void ApplyTicket(PrintDocument document, PrintQueue queue, PrintTicket ticket)
    {
        IntPtr hDevMode = IntPtr.Zero;
        try
        {
            using var converter = new PrintTicketConverter(queue.FullName, queue.ClientPrintSchemaVersion);
            var devMode = converter.ConvertPrintTicketToDevMode(ticket, BaseDevModeType.UserDefault);
            hDevMode = Marshal.AllocHGlobal(devMode.Length);
            Marshal.Copy(devMode, 0, hDevMode, devMode.Length);
            document.PrinterSettings.SetHdevmode(hDevMode);
            document.DefaultPageSettings.SetHdevmode(hDevMode);
        }
        catch (Exception)
        {
            // The driver's default settings are used.
        }
        finally
        {
            if (hDevMode != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(hDevMode);
            }
        }
    }

    /// <summary>Renders one page (white background) to a 24-bit GDI bitmap at <see cref="BitmapDpi"/>.</summary>
    private static Gdi.Bitmap RenderPageBitmap(TableLayout layout, int pageNumber, Size pageSize)
    {
        var visual = new DrawingVisual();
        using (var dc = visual.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White, null, new Rect(pageSize));
            layout.Render(dc, pageNumber);
        }

        var width = (int)Math.Ceiling(pageSize.Width * BitmapDpi / 96);
        var height = (int)Math.Ceiling(pageSize.Height * BitmapDpi / 96);
        var target = new RenderTargetBitmap(width, height, BitmapDpi, BitmapDpi, PixelFormats.Pbgra32);
        target.Render(visual);
        var source = new FormatConvertedBitmap(target, PixelFormats.Bgr24, null, 0);

        var bitmap = new Gdi.Bitmap(width, height, GdiImaging.PixelFormat.Format24bppRgb);
        bitmap.SetResolution((float)BitmapDpi, (float)BitmapDpi);
        var data = bitmap.LockBits(new Gdi.Rectangle(0, 0, width, height),
            GdiImaging.ImageLockMode.WriteOnly, GdiImaging.PixelFormat.Format24bppRgb);
        try
        {
            source.CopyPixels(Int32Rect.Empty, data.Scan0, data.Stride * height, data.Stride);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
        return bitmap;
    }
}
