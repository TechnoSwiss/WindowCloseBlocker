using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WindowCloseBlocker;

/// <summary>
/// A small always-on-top window parked over the top-right corner of the primary screen,
/// where a maximized window's close button lives. It swallows taps/clicks without ever
/// taking focus away from the app underneath.
/// </summary>
sealed class BlockerForm : Form
{
    const int WS_EX_TOPMOST = 0x00000008;
    const int WS_EX_TOOLWINDOW = 0x00000080; // keeps it out of Alt+Tab and the taskbar
    const int WS_EX_NOACTIVATE = 0x08000000; // tapping it never steals focus
    const int WM_MOUSEACTIVATE = 0x0021;
    const int MA_NOACTIVATE = 3;

    static readonly IntPtr HWND_TOPMOST = new(-1);
    const uint SWP_NOSIZE = 0x0001, SWP_NOMOVE = 0x0002, SWP_NOACTIVATE = 0x0010, SWP_NOOWNERZORDER = 0x0200;

    readonly System.Windows.Forms.Timer _watchdog;
    BlockerSize _size;
    Rectangle _lastScreenBounds;

    /// <summary>Set by the tray when the app is really exiting; otherwise close requests are ignored.</summary>
    public bool AllowClose { get; set; }

    public BlockerForm(BlockerSize size)
    {
        _size = size;

        Text = "Window Close Blocker";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = true;
        AutoScaleMode = AutoScaleMode.None; // sizing is done by hand from DeviceDpi
        BackColor = Color.FromArgb(32, 32, 32);
        Opacity = 0.75;
        DoubleBuffered = true;

        // Screen rotation and resolution changes.
        SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;

        // Belt and braces: rotation events can arrive before the new bounds are reported,
        // and other topmost windows can push us down, so re-check every second.
        _watchdog = new System.Windows.Forms.Timer { Interval = 1000 };
        _watchdog.Tick += (_, _) =>
        {
            if (!Visible) return;
            Reposition();
            KeepOnTop();
        };
        _watchdog.Start();
    }

    public BlockerSize BlockerSize
    {
        get => _size;
        set { _size = value; Reposition(force: true); }
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            return cp;
        }
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WM_MOUSEACTIVATE)
        {
            m.Result = (IntPtr)MA_NOACTIVATE;
            return;
        }
        base.WndProc(ref m);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Reposition(force: true);
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            Reposition(force: true);
            KeepOnTop();
        }
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        Reposition(force: true);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!AllowClose) e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        float iconSize = Math.Min(Width, Height) * 0.6f;
        var r = new RectangleF((Width - iconSize) / 2f, (Height - iconSize) / 2f, iconSize, iconSize);
        Icons.DrawNoSymbol(e.Graphics, r, Icons.ActiveRed);
    }

    void OnDisplaySettingsChanged(object? sender, EventArgs e)
    {
        if (IsHandleCreated && !IsDisposed)
            BeginInvoke(() => Reposition(force: true));
    }

    void Reposition(bool force = false)
    {
        var screen = Screen.PrimaryScreen?.Bounds ?? Rectangle.Empty;
        if (screen.IsEmpty || (!force && screen == _lastScreenBounds))
            return;
        _lastScreenBounds = screen;

        // Logical (100% scale) sizes. Windows 11 caption buttons are ~46x32; browsers'
        // close buttons sit a little taller, so the default leaves some margin.
        var (w, h) = _size switch
        {
            BlockerSize.Small => (48, 34),
            BlockerSize.Large => (80, 56),
            _ => (62, 44),
        };
        float scale = DeviceDpi / 96f;
        int pw = (int)Math.Round(w * scale);
        int ph = (int)Math.Round(h * scale);

        Bounds = new Rectangle(screen.Right - pw, screen.Top, pw, ph);
        Invalidate();
    }

    void KeepOnTop()
    {
        if (IsHandleCreated)
            SetWindowPos(Handle, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOOWNERZORDER);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            _watchdog.Dispose();
        }
        base.Dispose(disposing);
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
}
