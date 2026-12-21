using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Data;
using Microsoft.Win32;
using SpoolBuddyViewer.Localization;
using SpoolBuddyViewer.Models;
using SpoolBuddyViewer.Services;

namespace SpoolBuddyViewer.ViewModels;

/// <summary>Entry of the material filter. Value null means "all materials".</summary>
public sealed class MaterialOption(string? value) : ObservableObject
{
    public string? Value { get; } = value;

    public string Display => Value ?? TranslationSource.Instance["AllMaterials"];

    public void RefreshDisplay() => OnPropertyChanged(nameof(Display));
}

public sealed class MainViewModel : ObservableObject
{
    private readonly AppSettings _settings;
    private string? _currentFile;
    private MaterialOption _selectedMaterial;
    private string _colorFilter = "";
    private Filament? _selectedFilament;
    private LanguageOption _selectedLanguage;

    public MainViewModel(AppSettings settings)
    {
        _settings = settings;
        _selectedLanguage = TranslationSource.SupportedLanguages.FirstOrDefault(l => l.Code == settings.Language)
                            ?? TranslationSource.SupportedLanguages[0];

        FilteredFilaments = CollectionViewSource.GetDefaultView(Filaments);
        FilteredFilaments.Filter = FilterFilament;
        FilteredFilaments.SortDescriptions.Add(new SortDescription(nameof(Filament.Name), ListSortDirection.Ascending));

        Materials.Add(new MaterialOption(null));
        _selectedMaterial = Materials[0];

        OpenCommand = new RelayCommand(OpenFile);
        ReloadCommand = new RelayCommand(() => LoadFile(_currentFile!), () => _currentFile is not null);
        ClearFiltersCommand = new RelayCommand(ClearFilters, () => IsFiltered);

        TranslationSource.Instance.PropertyChanged += (_, _) =>
        {
            foreach (var m in Materials)
            {
                m.RefreshDisplay();
            }
            OnPropertyChanged(nameof(StatusText));
            OnPropertyChanged(nameof(WindowTitle));
            // Re-evaluates converters that use the language (dates, yes/no).
            var selected = SelectedFilament;
            SelectedFilament = null;
            SelectedFilament = selected;
        };
    }

    public ObservableCollection<Filament> Filaments { get; } = [];

    public ICollectionView FilteredFilaments { get; }

    public ObservableCollection<MaterialOption> Materials { get; } = [];

    public ObservableCollection<string> ColorNames { get; } = [];

    public IReadOnlyList<LanguageOption> Languages => TranslationSource.SupportedLanguages;

    public RelayCommand OpenCommand { get; }

    public RelayCommand ReloadCommand { get; }

    public RelayCommand ClearFiltersCommand { get; }

    public string? CurrentFile
    {
        get => _currentFile;
        private set
        {
            if (SetProperty(ref _currentFile, value))
            {
                OnPropertyChanged(nameof(WindowTitle));
                OnPropertyChanged(nameof(HasData));
            }
        }
    }

    public bool HasData => _currentFile is not null;

    public string WindowTitle => _currentFile is null
        ? TranslationSource.Instance["AppTitle"]
        : $"{Path.GetFileName(_currentFile)} - {TranslationSource.Instance["AppTitle"]}";

    public MaterialOption SelectedMaterial
    {
        get => _selectedMaterial;
        set
        {
            // The ComboBox sets null while the list is being rebuilt; keep the current choice then.
            if (value is not null && SetProperty(ref _selectedMaterial, value))
            {
                ApplyFilter();
            }
        }
    }

    public string ColorFilter
    {
        get => _colorFilter;
        set
        {
            if (SetProperty(ref _colorFilter, value ?? ""))
            {
                ApplyFilter();
            }
        }
    }

    public Filament? SelectedFilament
    {
        get => _selectedFilament;
        set => SetProperty(ref _selectedFilament, value);
    }

    public LanguageOption SelectedLanguage
    {
        get => _selectedLanguage;
        set
        {
            if (value is not null && SetProperty(ref _selectedLanguage, value))
            {
                TranslationSource.Instance.SetLanguage(value.Code);
                _settings.Language = value.Code;
                SettingsService.Save(_settings);
            }
        }
    }

    public bool IsFiltered => _selectedMaterial.Value is not null || !string.IsNullOrWhiteSpace(_colorFilter);

    /// <summary>Active filters as one line, e.g. "Material: PLA · Color: red" (used for printing).</summary>
    public string FilterSummary
    {
        get
        {
            var t = TranslationSource.Instance;
            var parts = new List<string>();
            if (_selectedMaterial.Value is { } material)
            {
                parts.Add($"{t["Material"]} {material}");
            }
            if (!string.IsNullOrWhiteSpace(_colorFilter))
            {
                parts.Add($"{t["Color"]} {_colorFilter.Trim()}");
            }
            return parts.Count == 0 ? t["PrintNoFilter"] : string.Join("  ·  ", parts);
        }
    }

    public string StatusText => Filaments.Count == 0
        ? TranslationSource.Instance["StatusNoData"]
        : TranslationSource.Instance.Format("StatusCount", FilteredFilaments.Cast<object>().Count(), Filaments.Count);

    public void LoadFile(string path)
    {
        IReadOnlyList<Filament> items;
        try
        {
            items = CsvFilamentReader.Read(path);
        }
        catch (Exception ex)
        {
            MessageBox.Show(
                TranslationSource.Instance.Format("LoadErrorMessage", path, ex.Message),
                TranslationSource.Instance["LoadErrorTitle"],
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        var previousMaterial = _selectedMaterial.Value;

        Filaments.Clear();
        foreach (var f in items)
        {
            Filaments.Add(f);
        }

        // Keep the "(all)" entry at index 0 so the list is never empty while it is rebuilt.
        while (Materials.Count > 1)
        {
            Materials.RemoveAt(Materials.Count - 1);
        }
        foreach (var m in items.Select(f => f.Polymer)
                     .Where(p => !string.IsNullOrWhiteSpace(p))
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .Order(StringComparer.CurrentCultureIgnoreCase))
        {
            Materials.Add(new MaterialOption(m));
        }
        _selectedMaterial = Materials.FirstOrDefault(m => m.Value == previousMaterial) ?? Materials[0];
        OnPropertyChanged(nameof(SelectedMaterial));

        ColorNames.Clear();
        foreach (var c in items.Select(f => f.ColorName)
                     .Where(c => !string.IsNullOrWhiteSpace(c))
                     .Distinct(StringComparer.CurrentCultureIgnoreCase)
                     .Order(StringComparer.CurrentCultureIgnoreCase))
        {
            ColorNames.Add(c);
        }

        CurrentFile = path;
        _settings.LastFile = path;
        SettingsService.Save(_settings);

        ApplyFilter();
        SelectedFilament = FilteredFilaments.Cast<Filament>().FirstOrDefault();
    }

    private void OpenFile()
    {
        var dialog = new OpenFileDialog
        {
            Title = TranslationSource.Instance["OpenDialogTitle"],
            Filter = TranslationSource.Instance["OpenDialogFilter"],
            InitialDirectory = _currentFile is null ? "" : Path.GetDirectoryName(_currentFile),
        };
        if (dialog.ShowDialog() == true)
        {
            LoadFile(dialog.FileName);
        }
    }

    private void ClearFilters()
    {
        _selectedMaterial = Materials[0];
        _colorFilter = "";
        OnPropertyChanged(nameof(SelectedMaterial));
        OnPropertyChanged(nameof(ColorFilter));
        ApplyFilter();
    }

    private void ApplyFilter()
    {
        FilteredFilaments.Refresh();
        OnPropertyChanged(nameof(StatusText));
        OnPropertyChanged(nameof(IsFiltered));
    }

    private bool FilterFilament(object item)
    {
        if (item is not Filament f)
        {
            return false;
        }

        if (_selectedMaterial.Value is { } material &&
            !string.Equals(f.Polymer, material, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var color = _colorFilter.Trim();
        if (color.Length > 0 &&
            !f.ColorName.Contains(color, StringComparison.CurrentCultureIgnoreCase) &&
            !f.ColorHex.Contains(color, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return true;
    }
}
