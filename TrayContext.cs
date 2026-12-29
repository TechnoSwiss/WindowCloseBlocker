namespace WindowCloseBlocker;

/// <summary>
/// Owns the tray icon and the blocker window, and the pause/resume state machine:
/// Active → (tap tray / menu) → paused for N seconds → auto-resume, or paused until resumed.
/// </summary>
sealed class TrayContext : ApplicationContext
{
    static readonly int[] PauseChoices = [5, 10, 15, 30, 60];

    readonly Settings _settings = Settings.Load();
    readonly BlockerForm _blocker;
    readonly NotifyIcon _tray;
    readonly Icon _activeIcon = Icons.CreateTrayIcon(Icons.ActiveRed);
    readonly Icon _pausedIcon = Icons.CreateTrayIcon(Icons.PausedGray);
    readonly System.Windows.Forms.Timer _resumeTimer = new() { Interval = 250 };

    readonly ToolStripMenuItem _pauseTimedItem;
    readonly ToolStripMenuItem _pauseIndefiniteItem;
    readonly ToolStripMenuItem _resumeItem;
    readonly ToolStripMenuItem _durationMenu;
    readonly ToolStripMenuItem _sizeMenu;
    readonly ToolStripMenuItem _startupItem;

    bool _paused;
    DateTime? _resumeAtUtc; // null while paused = paused until resumed by hand
    int _lastShownSeconds = -1;

    public TrayContext()
    {
        // Keep the Run entry pointing at wherever the exe lives now.
        if (Startup.IsEnabled) Startup.Set(true);

        _blocker = new BlockerForm(_settings.Size);

        _pauseTimedItem = new ToolStripMenuItem("", null, (_, _) => PauseFor(_settings.PauseSeconds));
        _pauseIndefiniteItem = new ToolStripMenuItem("Pause until I resume it", null, (_, _) => PauseIndefinitely());
        _resumeItem = new ToolStripMenuItem("Resume now", null, (_, _) => Resume());

        _durationMenu = new ToolStripMenuItem("Pause length");
        foreach (int seconds in PauseChoices)
        {
            var item = new ToolStripMenuItem(FormatSeconds(seconds)) { Tag = seconds };
            item.Click += (_, _) => { _settings.PauseSeconds = seconds; _settings.Save(); };
            _durationMenu.DropDownItems.Add(item);
        }

        _sizeMenu = new ToolStripMenuItem("Blocker size");
        foreach (var size in Enum.GetValues<BlockerSize>())
        {
            var item = new ToolStripMenuItem(size.ToString()) { Tag = size };
            item.Click += (_, _) => { _settings.Size = size; _settings.Save(); _blocker.BlockerSize = size; };
            _sizeMenu.DropDownItems.Add(item);
        }

        _startupItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => Startup.Set(!Startup.IsEnabled));

        var menu = new ContextMenuStrip();
        menu.Items.AddRange(new ToolStripItem[]
        {
            _pauseTimedItem,
            _pauseIndefiniteItem,
            _resumeItem,
            new ToolStripSeparator(),
            _durationMenu,
            _sizeMenu,
            _startupItem,
            new ToolStripSeparator(),
            new ToolStripMenuItem("Exit", null, (_, _) => ExitApp()),
        });
        menu.Opening += (_, _) => RefreshMenu();

        _tray = new NotifyIcon { ContextMenuStrip = menu, Visible = true };
        _tray.MouseClick += (_, e) =>
        {
            // A plain tap/left-click is the quick toggle.
            if (e.Button != MouseButtons.Left) return;
            if (_paused) Resume();
            else PauseFor(_settings.PauseSeconds);
        };

        _resumeTimer.Tick += (_, _) => OnResumeTimerTick();

        Resume();
    }

    void PauseFor(int seconds)
    {
        _paused = true;
        _resumeAtUtc = DateTime.UtcNow.AddSeconds(seconds);
        _lastShownSeconds = -1;
        _blocker.Hide();
        _resumeTimer.Start();
        UpdateTray();
    }

    void PauseIndefinitely()
    {
        _paused = true;
        _resumeAtUtc = null;
        _resumeTimer.Stop();
        _blocker.Hide();
        UpdateTray();
    }

    void Resume()
    {
        _paused = false;
        _resumeAtUtc = null;
        _resumeTimer.Stop();
        _blocker.Show();
        UpdateTray();
    }

    void OnResumeTimerTick()
    {
        if (_resumeAtUtc is not { } resumeAt) return;
        if (DateTime.UtcNow >= resumeAt)
        {
            Resume();
            return;
        }
        int remaining = SecondsLeft();
        if (remaining != _lastShownSeconds) UpdateTray();
    }

    int SecondsLeft() =>
        _resumeAtUtc is { } t ? Math.Max(0, (int)Math.Ceiling((t - DateTime.UtcNow).TotalSeconds)) : 0;

    void UpdateTray()
    {
        _tray.Icon = _paused ? _pausedIcon : _activeIcon;
        if (!_paused)
        {
            _tray.Text = "Close Blocker: on (tap to pause)";
        }
        else if (_resumeAtUtc is null)
        {
            _tray.Text = "Close Blocker: paused (tap to resume)";
        }
        else
        {
            _lastShownSeconds = SecondsLeft();
            _tray.Text = $"Close Blocker: back in {_lastShownSeconds}s (tap to resume)";
        }
    }

    void RefreshMenu()
    {
        _pauseTimedItem.Text = $"Pause for {FormatSeconds(_settings.PauseSeconds)}";
        _pauseIndefiniteItem.Enabled = !(_paused && _resumeAtUtc is null);
        _resumeItem.Enabled = _paused;

        foreach (ToolStripMenuItem item in _durationMenu.DropDownItems)
            item.Checked = (int)item.Tag! == _settings.PauseSeconds;
        foreach (ToolStripMenuItem item in _sizeMenu.DropDownItems)
            item.Checked = (BlockerSize)item.Tag! == _settings.Size;

        _startupItem.Checked = Startup.IsEnabled;
    }

    static string FormatSeconds(int s) =>
        s % 60 == 0 ? (s == 60 ? "1 minute" : $"{s / 60} minutes") : $"{s} seconds";

    void ExitApp()
    {
        _tray.Visible = false;
        _blocker.AllowClose = true;
        _blocker.Close();
        ExitThread();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _resumeTimer.Dispose();
            _tray.Dispose();
            _blocker.Dispose();
            _activeIcon.Dispose();
            _pausedIcon.Dispose();
        }
        base.Dispose(disposing);
    }
}
