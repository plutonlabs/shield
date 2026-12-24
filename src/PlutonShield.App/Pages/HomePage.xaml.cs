using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using PlutonShield.Core.Filters;
using PlutonShield.Core.Runtime;
using Windows.UI;

namespace PlutonShield.App.Pages;

public sealed partial class HomePage : Page
{
    private DispatcherTimer? _timer;
    private bool _updatingToggle;
    private bool _updatingMode;

    public HomePage() => InitializeComponent();

    private static ShieldRuntime Rt => App.Runtime;

    private void Page_Loaded(object sender, RoutedEventArgs e)
    {
        Rt.Changed += OnChanged;
        Rt.Settings.Changed += OnChanged;
        _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _timer.Tick += (_, _) => RefreshStats();
        _timer.Start();
        Refresh();
    }

    private void Page_Unloaded(object sender, RoutedEventArgs e)
    {
        Rt.Changed -= OnChanged;
        Rt.Settings.Changed -= OnChanged;
        _timer?.Stop();
    }

    private void OnChanged(object? sender, EventArgs e) => DispatcherQueue.TryEnqueue(Refresh);

    private void Refresh()
    {
        var state = Rt.State;
        var (color, title, sub) = state switch
        {
            ProtectionState.On => (Color.FromArgb(255, 0, 150, 112), Loc.T("home.on"),
                Loc.T("home.on.sub", Rt.Engine.LoadedVersion ?? Loc.T("home.nofilters.value"))),
            ProtectionState.Starting => (Color.FromArgb(255, 200, 150, 0), Loc.T("home.starting.title"), ""),
            ProtectionState.Error => (Color.FromArgb(255, 192, 57, 43), Loc.T("home.error"), Rt.Error ?? ""),
            _ => (Color.FromArgb(255, 140, 150, 160), Loc.T("home.off"), Loc.T("home.off.sub")),
        };

        Disc.Fill = new SolidColorBrush(color);
        StatusText.Text = title;
        SubText.Text = sub;
        Busy.IsActive = state == ProtectionState.Starting;
        ShieldGlyph.Visibility = state == ProtectionState.Starting ? Visibility.Collapsed : Visibility.Visible;

        _updatingToggle = true;
        Toggle.IsOn = state is ProtectionState.On or ProtectionState.Starting;
        Toggle.IsEnabled = state != ProtectionState.Starting;
        // No text on the switch any more: screen readers still get its name.
        Microsoft.UI.Xaml.Automation.AutomationProperties.SetName(Toggle, Loc.T("home.toggle"));
        _updatingToggle = false;

        RefreshMode();

        // Messages that need an action from the user.
        var cert = state == ProtectionState.Error && (Rt.Error?.Contains("certificate", StringComparison.OrdinalIgnoreCase) ?? false);
        if (cert)
        {
            Banner.Severity = InfoBarSeverity.Warning;
            Banner.Title = Loc.T("home.cert.title");
            Banner.Message = Loc.T("home.cert.msg");
            BannerButton.Visibility = Visibility.Visible;
            Banner.IsOpen = true;
        }
        else if (Rt.Engine.Current is null && !Rt.IsUpdating)
        {
            Banner.Severity = InfoBarSeverity.Informational;
            Banner.Title = Loc.T("home.nofilters.title");
            Banner.Message = Loc.T("home.nofilters.msg");
            BannerButton.Visibility = Visibility.Collapsed;
            Banner.IsOpen = true;
        }
        else
        {
            Banner.IsOpen = false;
        }

        RefreshStats();
    }

    private void RefreshMode()
    {
        var mode = FilterProfiles.ModeOf(Rt.Settings.Current);
        var name = FilterProfiles.NameOf(mode);

        _updatingMode = true;
        ModeStandard.Text = Loc.T("mode.standard");
        ModeAggressive.Text = Loc.T("mode.aggressive");
        ModeCustom.Text = Loc.T("mode.custom");
        ModeBar.SelectedItem = mode switch
        {
            FilterMode.Aggressive => ModeAggressive,
            FilterMode.Custom => ModeCustom,
            _ => ModeStandard,
        };
        ModeHint.Text = Loc.T("mode." + name + ".hint");
        _updatingMode = false;
    }

    private void ModeBar_SelectionChanged(SelectorBar sender, SelectorBarSelectionChangedEventArgs args)
    {
        if (_updatingMode || sender.SelectedItem?.Tag is not string tag) return;
        if (!Enum.TryParse<FilterMode>(tag, ignoreCase: true, out var mode) || mode == FilterProfiles.ModeOf(Rt.Settings.Current)) return;

        var dir = Rt.Engine.LoadedDir ?? Rt.Filters.BestDir;
        var manifest = dir is null ? null : Rt.Filters.ReadManifest(dir);
        Rt.Settings.Update(s => FilterProfiles.Select(s, mode, manifest));
    }

    private void RefreshStats()
    {
        var s = Rt.Stats.Snapshot();
        BlockedText.Text = (s.Blocked + s.Redirected).ToString("N0");
        TotalText.Text = s.TotalBlockedEver.ToString("N0");
        PagesText.Text = s.PagesCleaned.ToString("N0");
        RequestsText.Text = s.Requests.ToString("N0");
    }

    private async void Toggle_Toggled(object sender, RoutedEventArgs e)
    {
        if (_updatingToggle) return;
        await Rt.SetProtectionAsync(Toggle.IsOn);
    }

    private async void TestButton_Click(object sender, RoutedEventArgs e)
    {
        TestSummary.Text = "";
        TestLines.Text = "";
        if (Rt.State != ProtectionState.On)
        {
            TestSummary.Text = Loc.T("home.test.off");
            return;
        }

        TestButton.IsEnabled = false;
        TestBusy.IsActive = true;
        try
        {
            var steps = await SelfTest.RunAsync(Rt);
            TestLines.Text = string.Join("\n", steps.Select(s =>
                $"{(s.Ok ? "\u2713" : "\u2717")}  {Loc.T("selftest." + s.Id)}: {s.Detail}"));
            TestSummary.Text = steps.All(s => s.Ok) ? Loc.T("home.test.pass") : Loc.T("home.test.fail");
        }
        catch (Exception ex)
        {
            TestSummary.Text = Loc.T("settings.diag.fail", ex.Message);
        }
        finally
        {
            TestBusy.IsActive = false;
            TestButton.IsEnabled = true;
        }
    }

    private async void BannerButton_Click(object sender, RoutedEventArgs e)
    {
        await Rt.SetProtectionAsync(true); // trusts the certificate (Windows asks), then starts
    }
}
