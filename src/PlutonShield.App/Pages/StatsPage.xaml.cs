using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlutonShield.Core.Proxy;
using PlutonShield.Core.Settings;
using PlutonShield.Core.Stats;

namespace PlutonShield.App.Pages;

public sealed partial class StatsPage : Page
{
    private DispatcherTimer? _timer;
    private bool _pointerOverLog;
    private IReadOnlyList<BlockedEntry> _shown = Array.Empty<BlockedEntry>();

    public StatsPage() => InitializeComponent();

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
        _timer.Tick += (_, _) => Refresh();
        _timer.Start();
        Refresh();
        ShowAllowed();
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e) => _timer?.Stop();

    private void Refresh()
    {
        var s = App.Runtime.Stats.Snapshot();
        SummaryText.Text = Loc.T("stats.summary", s.Since.ToString("d", Loc.Culture), s.TotalBlockedEver.ToString("N0", Loc.Culture), s.Requests.ToString("N0", Loc.Culture),
            s.Blocked.ToString("N0", Loc.Culture), s.Redirected.ToString("N0", Loc.Culture), s.Rewritten.ToString("N0", Loc.Culture), s.PagesCleaned.ToString("N0", Loc.Culture), s.PopupsBlocked.ToString("N0", Loc.Culture));

        TopList.Items.Clear();
        foreach (var kv in s.TopHosts)
        {
            TopList.Items.Add($"{kv.Value.ToString("N0", Loc.Culture),8}   {kv.Key}");
        }

        // The buttons must not move away from under the pointer while someone is about to press one.
        if (_pointerOverLog || PauseButton.IsChecked == true || s.Recent.SequenceEqual(_shown)) return;
        _shown = s.Recent;
        ShowLog();
    }

    // A mouse or pen only: a finger does not hover, and would leave the log standing still after it is lifted.
    private void LogArea_PointerEntered(object sender, PointerRoutedEventArgs e) =>
        _pointerOverLog = e.Pointer.PointerDeviceType != Microsoft.UI.Input.PointerDeviceType.Touch;

    private void LogArea_PointerExited(object sender, PointerRoutedEventArgs e)
    {
        // Also raised (bubbling up) when the pointer only moves from one part of the list to another.
        var p = e.GetCurrentPoint(LogArea).Position;
        _pointerOverLog = _pointerOverLog && p.X > 0 && p.Y > 0 && p.X < LogArea.ActualWidth && p.Y < LogArea.ActualHeight;
    }

    private void ShowLog()
    {
        var settings = App.Runtime.Settings.Current;
        RecentList.Items.Clear();
        foreach (var entry in _shown)
        {
            RecentList.Items.Add(new ListViewItem { Content = LogRow(entry, settings), HorizontalContentAlignment = HorizontalAlignment.Stretch });
        }
    }

    private FrameworkElement LogRow(BlockedEntry entry, AppSettings settings)
    {
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(new TextBlock { Text = entry.Host, TextTrimming = TextTrimming.CharacterEllipsis });
        var details = $"{entry.Time:HH:mm:ss}  {entry.Action}  {entry.Type}";
        if (entry.Page.Length > 0) details += "  " + Loc.T("stats.log.page", entry.Page);
        text.Children.Add(new TextBlock
        {
            Text = details,
            TextTrimming = TextTrimming.CharacterEllipsis,
            Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            Opacity = 0.7,
        });
        ToolTipService.SetToolTip(text, entry.Host + "\n" + details);

        var row = new Grid { ColumnSpacing = 8, Padding = new Thickness(0, 4, 0, 4) };
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        row.Children.Add(text);

        if (!entry.CanAllow) return row;

        // The site is the page that made the request; for a blocked page or pop-up with no known page, only the domain.
        var page = entry.Page;
        var siteAllowed = page.Length > 0 && HostRules.IsExcluded(page, settings.AllowedSites);
        var hostAllowed = HostRules.IsExcluded(entry.Host, settings.AllowedHosts);

        AddButton(row, 1, "stats.allow.host", entry.Host, !hostAllowed && !siteAllowed,
            () => Allow(entry.Host, s => AllowList.AllowHost(s, entry.Host)));
        if (page.Length > 0)
        {
            AddButton(row, 2, "stats.allow.site", page, !siteAllowed,
                () => Allow(AllowList.SiteOf(page), s => AllowList.AllowSite(s, page)));
        }

        return row;
    }

    private static void AddButton(Grid row, int column, string key, string host, bool enabled, Action click)
    {
        var button = new Button { Content = Loc.T(key), IsEnabled = enabled, VerticalAlignment = VerticalAlignment.Center };
        ToolTipService.SetToolTip(button, Loc.T(key + ".tip", host));
        button.Click += (_, _) => click();
        Grid.SetColumn(button, column);
        row.Children.Add(button);
    }

    private void Allow(string name, Action<AppSettings> change)
    {
        App.Runtime.Settings.Update(change);
        AllowedBar.Message = Loc.T("stats.allow.done", name);
        AllowedBar.IsOpen = true;
        ShowLog(); // the same lines, with the buttons that no longer apply greyed out
        ShowAllowed();
    }

    private void ShowAllowed()
    {
        var settings = App.Runtime.Settings.Current;
        AllowedList.Children.Clear();
        foreach (var host in settings.AllowedSites) AddAllowed("stats.allowed.site", host, s => s.AllowedSites.Remove(host));
        foreach (var host in settings.AllowedHosts) AddAllowed("stats.allowed.host", host, s => s.AllowedHosts.Remove(host));
        NothingAllowedText.Visibility = AllowedList.Children.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void AddAllowed(string kindKey, string host, Action<AppSettings> remove)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12 };
        row.Children.Add(new TextBlock { Text = $"{Loc.T(kindKey)}: {host}", VerticalAlignment = VerticalAlignment.Center });
        var button = new HyperlinkButton { Content = Loc.T("stats.allowed.remove") };
        button.Click += (_, _) =>
        {
            App.Runtime.Settings.Update(remove);
            AllowedBar.IsOpen = false;
            ShowLog();
            ShowAllowed();
        };
        row.Children.Add(button);
        AllowedList.Children.Add(row);
    }
}
