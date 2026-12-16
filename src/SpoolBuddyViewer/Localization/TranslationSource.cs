using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace SpoolBuddyViewer.Localization;

/// <summary>A language the user can pick in the UI.</summary>
public sealed record LanguageOption(string Code, string DisplayName)
{
    public override string ToString() => DisplayName;
}

/// <summary>
/// Central access to all UI texts in Resources\Strings*.resx.
/// XAML binds to the indexer (via {loc:Loc Key}), so switching the language updates the UI live.
/// </summary>
public sealed class TranslationSource : INotifyPropertyChanged
{
    public static TranslationSource Instance { get; } = new();

    /// <summary>
    /// To add a language: copy Resources\Strings.resx to Strings.&lt;code&gt;.resx, translate the values,
    /// add the code to SatelliteResourceLanguages in the .csproj and add one line here.
    /// </summary>
    public static IReadOnlyList<LanguageOption> SupportedLanguages { get; } =
    [
        new("en", "English"),
        new("de", "Deutsch"),
    ];

    private readonly ResourceManager _resources =
        new("SpoolBuddyViewer.Resources.Strings", typeof(TranslationSource).Assembly);

    private CultureInfo _culture = CultureInfo.GetCultureInfo("en");

    public event PropertyChangedEventHandler? PropertyChanged;

    public CultureInfo Culture => _culture;

    public string this[string key] => _resources.GetString(key, _culture) ?? $"[{key}]";

    public string Format(string key, params object[] args) => string.Format(_culture, this[key], args);

    public void SetLanguage(string? code)
    {
        var option = SupportedLanguages.FirstOrDefault(l => l.Code == code) ?? SupportedLanguages[0];
        _culture = CultureInfo.GetCultureInfo(option.Code);
        CultureInfo.CurrentUICulture = _culture;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Culture)));
    }
}
