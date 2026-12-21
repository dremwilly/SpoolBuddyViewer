using System.Windows.Data;
using System.Windows.Markup;

namespace SpoolBuddyViewer.Localization;

/// <summary>
/// XAML usage: Text="{loc:Loc OpenFile}". Binds to the text with that key in Resources\Strings.resx
/// and updates automatically when the language changes.
/// </summary>
[MarkupExtensionReturnType(typeof(object))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension() { }

    public LocExtension(string key) => Key = key;

    [ConstructorArgument("key")]
    public string Key { get; set; } = "";

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var binding = new Binding($"[{Key}]")
        {
            Source = TranslationSource.Instance,
            Mode = BindingMode.OneWay,
        };
        return binding.ProvideValue(serviceProvider);
    }
}
