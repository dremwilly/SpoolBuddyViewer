namespace SpoolBuddyViewer.Models;

/// <summary>One filament entry of a SpoolBuddy CSV export.</summary>
public sealed class Filament
{
    public string Id { get; init; } = "";
    public string Name { get; init; } = "";
    public string Brand { get; init; } = "";
    public string Polymer { get; init; } = "";
    public string Modifiers { get; init; } = "";
    public string ColorName { get; init; } = "";
    public string ColorHex { get; init; } = "";
    public double? DiameterMm { get; init; }
    public string TrackingMode { get; init; } = "";
    public double? TotalWeightG { get; init; }
    public double? RemainingWeightG { get; init; }
    public double? UsedWeightG { get; init; }
    public double? RemainingPercent { get; init; }
    public int? SpoolCount { get; init; }
    public int? ActiveSpoolCount { get; init; }
    public string PartNumber { get; init; } = "";
    public string StorageLocation { get; init; } = "";
    public bool IsFavorite { get; init; }
    public string Notes { get; init; } = "";
    public DateTimeOffset? CreatedAt { get; init; }
    public DateTimeOffset? UpdatedAt { get; init; }

    /// <summary>Material type plus modifiers, e.g. "PLA Silk".</summary>
    public string MaterialDisplay =>
        string.IsNullOrWhiteSpace(Modifiers) ? Polymer : $"{Polymer} {Modifiers}";

    public bool HasNotes => !string.IsNullOrWhiteSpace(Notes);
}
