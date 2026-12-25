using H.NotifyIcon;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using PlutonShield.Core.Logging;
using PlutonShield.Core.Runtime;

namespace PlutonShield.App;

/// <summary>The icon next to the clock: left click opens the window, right click shows a small menu.</summary>
public sealed class TrayController : IDisposable
{
    private readonly MainWindow _window;
    private readonly ShieldRuntime _runtime;
    private readonly TaskbarIcon _icon;
    private readonly MenuFlyoutItem _toggleItem;
    private MenuFlyoutItem _updateItem = null!;
    private MenuFlyoutItem _openItem = null!;
    private MenuFlyoutItem _quitItem = null!;
    private readonly string _onIcon;
    private readonly string _offIcon;
    private bool? _shownOn; // which of the two icons is in the tray now

    public TrayController(MainWindow window, ShieldRuntime runtime, Action exit)
    {
        _window = window;
        _runtime = runtime;

        var assets = Path.Combine(AppContext.BaseDirectory, "Assets");
        _onIcon = Path.Combine(assets, "plutonshield.ico");
        _offIcon = Path.Combine(assets, "plutonshield-off.ico");

        var open = new MenuFlyoutItem { Text = Loc.T("tray.open") };
        open.Click += (_, _) => _window.ShowAndFocus();

        _toggleItem = new MenuFlyoutItem { Text = Loc.T("tray.pause") };
        _toggleItem.Click += async (_, _) =>
        {
            try { await _runtime.SetProtectionAsync(_runtime.State != ProtectionState.On); }
            catch (Exception ex) { Log.Error("tray toggle: " + ex); }
        };

        _updateItem = new MenuFlyoutItem { Text = Loc.T("tray.update") };
        var update = _updateItem;
        update.Click += async (_, _) =>
        {
            try { await _runtime.UpdateFiltersAsync(); }
            catch (Exception ex) { Log.Error("tray update: " + ex); }
        };

        _openItem = open;
        var quit = new MenuFlyoutItem { Text = Loc.T("tray.quit") };
        _quitItem = quit;
        quit.Click += (_, _) => exit();

        var menu = new MenuFlyout();
        menu.Items.Add(open);
        menu.Items.Add(_toggleItem);
        menu.Items.Add(update);
        menu.Items.Add(new MenuFlyoutSeparator());
        menu.Items.Add(quit);

        var show = new XamlUICommand();
        show.ExecuteRequested += (_, _) => _window.ShowAndFocus();

        _icon = new TaskbarIcon
        {
            ToolTipText = "Pluton Shield",
            ContextFlyout = menu,
            LeftClickCommand = show,
            NoLeftClickDelay = true,
        };
        ShowIcon(on: false);
        _icon.ForceCreate();

        _runtime.Changed += (_, _) => _window.DispatcherQueue.TryEnqueue(Refresh);
        Loc.Changed += (_, _) => _window.DispatcherQueue.TryEnqueue(Refresh);
        Refresh();
    }

    private void Refresh()
    {
        var on = _runtime.State == ProtectionState.On;
        _icon.ToolTipText = Loc.T(on ? "tray.tip.on" : "tray.tip.off");
        _toggleItem.Text = Loc.T(on ? "tray.pause" : "tray.resume");
        _openItem.Text = Loc.T("tray.open");
        _updateItem.Text = Loc.T("tray.update");
        _quitItem.Text = Loc.T("tray.quit");
        ShowIcon(on);
    }

    /// <summary>
    /// TaskbarIcon disposes the icon it had when it gets another one, so an Icon object must never be given to it a
    /// second time (that ended the app when protection was switched off): every change loads a new one from the file.
    /// </summary>
    private void ShowIcon(bool on)
    {
        if (_shownOn == on || LoadIcon(on ? _onIcon : _offIcon) is not { } icon) return;
        _icon.Icon = icon;
        _shownOn = on;
    }

    private static System.Drawing.Icon? LoadIcon(string path)
    {
        try { return new System.Drawing.Icon(path); }
        catch (Exception ex)
        {
            Log.Warn($"tray icon {path}: {ex.Message}");
            return null;
        }
    }

    public void Dispose() => _icon.Dispose();
}
