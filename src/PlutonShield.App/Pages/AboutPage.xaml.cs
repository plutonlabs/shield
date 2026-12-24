using System.Diagnostics;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace PlutonShield.App.Pages;

/// <summary>Who makes Pluton Shield, and where to find them.</summary>
public sealed partial class AboutPage : Page
{
    public AboutPage() => InitializeComponent();

    private void Link_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not HyperlinkButton { Tag: string url }) return;
        try
        {
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        }
        catch (Exception)
        {
            // No browser could be started: show the address so that it can be typed.
            ErrorBar.Message = url;
            ErrorBar.IsOpen = true;
        }
    }
}
