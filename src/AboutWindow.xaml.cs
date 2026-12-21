using System.Diagnostics;
using System.Reflection;
using System.Windows;
using System.Windows.Navigation;
using SpoolBuddyViewer.Localization;

namespace SpoolBuddyViewer;

public partial class AboutWindow : Window
{
    public AboutWindow()
    {
        InitializeComponent();
        var version = Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "";
        VersionText.Text = TranslationSource.Instance.Format("AboutVersion", version);
    }

    private void OnRequestNavigate(object sender, RequestNavigateEventArgs e)
    {
        // Opens the link in the default browser.
        Process.Start(new ProcessStartInfo(e.Uri.AbsoluteUri) { UseShellExecute = true });
        e.Handled = true;
    }
}
