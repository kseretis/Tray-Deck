using TrayDeck.Forms;
using TrayDeck.Models;
using Microsoft.Win32;

namespace TrayDeck;

/// <summary>Owns the tray icon and the pop-up. The app has no main window.</summary>
internal sealed class TrayContext : ApplicationContext
{
    private const int LeaveCheckInterval = 250; // ms between checks whether the pointer has left

    private readonly AppSettings _settings;
    private readonly FlyoutForm _flyout;
    private readonly JsonStore<UserSettings> _userSettingsStore;
    private readonly UserSettings _userSettings;
    private readonly System.Windows.Forms.Timer _hoverTimer = new();
    private Point _lastOnIcon;
    private bool _hoverHandled; // do not open again until the pointer has left the icon
    private long _lastInside; // when the pointer was last on the icon or the pop-up

    private readonly Icon _icon = new(typeof(TrayContext).Assembly.GetManifestResourceStream("TrayDeck.ico")!);
    private readonly NotifyIcon _tray;
    private const string StartupRegistryKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string StartupValueName = "TrayDeck";

    public TrayContext(AppSettings settings)
    {
        _settings = settings;
        _flyout = new FlyoutForm(
            settings.AppName, new JsonStore<List<Item>>(AppSettings.ResolvePath(settings.DeckPath)));
        _userSettingsStore = new JsonStore<UserSettings>(AppSettings.ResolvePath(settings.UserSettingsPath));
        _userSettings = _userSettingsStore.Load();

        var hoverOption = new ToolStripMenuItem("Open on hover")
        {
            CheckOnClick = true,
            Checked = _userSettings.OpenOnHover
        };
        hoverOption.CheckedChanged += (_, _) => SetOpenOnHover(hoverOption.Checked);

        var startupOption = new ToolStripMenuItem("Open when Windows starts")
        {
            CheckOnClick = true,
            Checked = _userSettings.StartWithWindows
        };
        startupOption.CheckedChanged += (_, _) => SetStartWithWindows(startupOption.Checked);

        var menu = new ContextMenuStrip();
        menu.Items.Add("Open", null, (_, _) => _flyout.ShowNearTray());
        menu.Items.Add(hoverOption);
        menu.Items.Add(startupOption);
        menu.Items.Add("Exit", null, (_, _) => ExitThread());

        _tray = new NotifyIcon
        {
            Icon = _icon,
            Text = settings.AppName,
            ContextMenuStrip = menu,
            Visible = true
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left) _flyout.Toggle();
        };
        _tray.MouseDown += (_, _) => _hoverHandled = true; // the click decides, not the hover
        _tray.MouseMove += (_, _) => OnIconMouseMove();
        _hoverTimer.Tick += (_, _) => OnHoverTick();
    }

    private void SetStartWithWindows(bool enabled)
    {
        try
        {
            using RegistryKey key = Registry.CurrentUser.OpenSubKey(StartupRegistryKey, writable: true)
                ?? Registry.CurrentUser.CreateSubKey(StartupRegistryKey, writable: true);
            if (enabled)
            {
                string executablePath = Environment.ProcessPath
                    ?? throw new InvalidOperationException("Could not find the TrayDeck executable path.");
                key.SetValue(StartupValueName, $"\"{executablePath}\"");
            }
            else
            {
                key.DeleteValue(StartupValueName, throwOnMissingValue: false);
            }

            _userSettings.StartWithWindows = enabled;
            _userSettingsStore.Save(_userSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
        {
            MessageBox.Show($"The startup setting could not be changed.\n\n{ex.Message}", _settings.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void SetOpenOnHover(bool enabled)
    {
        _userSettings.OpenOnHover = enabled;
        try
        {
            _userSettingsStore.Save(_userSettings);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show($"The setting could not be saved.\n\n{ex.Message}", _settings.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void OnIconMouseMove()
    {
        if (!_userSettings.OpenOnHover) return;
        if (_hoverTimer.Enabled && Cursor.Position == _lastOnIcon) return;

        _lastOnIcon = Cursor.Position;
        _hoverTimer.Stop(); // start counting again: the pointer has to rest
        _hoverTimer.Interval = _hoverHandled ? LeaveCheckInterval : _settings.HoverOpenDelay;
        _hoverTimer.Start();
    }

    // Windows does not say when the pointer leaves a tray icon. It has left
    // when it is no longer at the last position the icon reported.
    private void OnHoverTick()
    {
        Point pointer = Cursor.Position;
        if (pointer == _lastOnIcon)
        {
            _lastInside = Environment.TickCount64;
            if (_hoverHandled) return;
            _hoverHandled = true;
            _hoverTimer.Interval = LeaveCheckInterval;
            _flyout.Peek();
            return;
        }

        _hoverHandled = false;
        if (!_flyout.IsPeeking)
        {
            _hoverTimer.Stop(); // closed, or in use: then it closes when it loses the focus
        }
        else if (_flyout.Bounds.Contains(pointer))
        {
            _lastInside = Environment.TickCount64;
        }
        else if (Environment.TickCount64 - _lastInside >= _settings.HoverCloseDelay)
        {
            _hoverTimer.Stop();
            _flyout.Hide();
        }
    }

    protected override void ExitThreadCore()
    {
        _hoverTimer.Dispose();
        _tray.Visible = false; // otherwise a ghost icon stays in the tray
        _tray.Dispose();
        _flyout.Dispose();
        _icon.Dispose();
        base.ExitThreadCore();
    }
}
