using System.Globalization;
using System.Text;
using SpoolBuddyViewer.Models;

namespace SpoolBuddyViewer.Services;

/// <summary>
/// Reads the CSV export of the SpoolBuddy iOS app. Columns are looked up by their header name,
/// so a different column order or missing optional columns do not break the import.
/// </summary>
public static class CsvFilamentReader
{
    public static IReadOnlyList<Filament> Read(string path)
    {
        // detectEncodingFromByteOrderMarks handles UTF-8 with or without BOM (umlauts like "Weiß").
        using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        return Parse(reader.ReadToEnd());
    }

    public static IReadOnlyList<Filament> Parse(string csvText)
    {
        var rows = SplitRows(csvText);
        if (rows.Count == 0)
        {
            throw new InvalidDataException("The file is empty.");
        }

        var header = rows[0]
            .Select((name, index) => (name: name.Trim(), index))
            .GroupBy(h => h.name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First().index, StringComparer.OrdinalIgnoreCase);

        if (!header.ContainsKey("Name") || !header.ContainsKey("Polymer") || !header.ContainsKey("Color Name") || !header.ContainsKey("Brand"))
        {
            throw new InvalidDataException("This does not look like a SpoolBuddy export! (columns like \"Name\" or \"Polymer\" or \"Brand\" or \"Color Name\"are missing).");
        }

        var result = new List<Filament>();
        foreach (var row in rows.Skip(1))
        {
            if (row.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            string Get(string column) =>
                header.TryGetValue(column, out var i) && i < row.Count ? row[i].Trim() : "";

            result.Add(new Filament
            {
                Id = Get("ID"),
                Name = Get("Name"),
                Brand = Get("Brand"),
                Polymer = Get("Polymer"),
                Modifiers = Get("Modifiers"),
                ColorName = Get("Color Name"),
                ColorHex = Get("Color Hex"),
                DiameterMm = ParseDouble(Get("Diameter (mm)")),
                TrackingMode = Get("Tracking Mode"),
                TotalWeightG = ParseDouble(Get("Total Weight (g)")),
                RemainingWeightG = ParseDouble(Get("Remaining Weight (g)")),
                UsedWeightG = ParseDouble(Get("Used Weight (g)")),
                RemainingPercent = ParseDouble(Get("Remaining %")),
                SpoolCount = ParseInt(Get("Spool Count")),
                ActiveSpoolCount = ParseInt(Get("Active Spool Count")),
                PartNumber = Get("Part Number"),
                StorageLocation = Get("Storage Location"),
                IsFavorite = ParseBool(Get("Is Favorite")),
                Notes = Get("Notes"),
                CreatedAt = ParseDate(Get("Created At")),
                UpdatedAt = ParseDate(Get("Updated At")),
            });
        }

        return result;
    }

    /// <summary>RFC 4180 style parser: supports quoted fields with commas, quotes ("") and line breaks.</summary>
    private static List<List<string>> SplitRows(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }
                continue;
            }

            switch (c)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    row.Add(field.ToString());
                    field.Clear();
                    break;
                case '\r':
                    break;
                case '\n':
                    row.Add(field.ToString());
                    field.Clear();
                    rows.Add(row);
                    row = new List<string>();
                    break;
                default:
                    field.Append(c);
                    break;
            }
        }

        if (field.Length > 0 || row.Count > 0)
        {
            row.Add(field.ToString());
            rows.Add(row);
        }

        return rows;
    }

    private static double? ParseDouble(string s) =>
        double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static int? ParseInt(string s) =>
        int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out var v) ? v : null;

    private static bool ParseBool(string s) =>
        s.Equals("Yes", StringComparison.OrdinalIgnoreCase) ||
        s.Equals("True", StringComparison.OrdinalIgnoreCase) ||
        s == "1";

    private static DateTimeOffset? ParseDate(string s) =>
        DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var v) ? v : null;
}
