using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace WindowCloseBlocker;

static class Icons
{
    public static readonly Color ActiveRed = Color.FromArgb(230, 60, 60);
    public static readonly Color PausedGray = Color.FromArgb(150, 150, 150);

    /// <summary>Draws the "no" symbol: a circle with a diagonal slash.</summary>
    public static void DrawNoSymbol(Graphics g, RectangleF bounds, Color color)
    {
        g.SmoothingMode = SmoothingMode.AntiAlias;
        float stroke = Math.Max(1.5f, bounds.Width * 0.14f);
        var circle = RectangleF.Inflate(bounds, -stroke / 2, -stroke / 2);

        using var pen = new Pen(color, stroke);
        g.DrawEllipse(pen, circle);

        float cx = circle.X + circle.Width / 2, cy = circle.Y + circle.Height / 2;
        float d = circle.Width / 2 * 0.7071f; // radius * cos(45°)
        g.DrawLine(pen, cx - d, cy - d, cx + d, cy + d);
    }

    public static Icon CreateTrayIcon(Color color)
    {
        int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
        using var bmp = new Bitmap(size, size);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            DrawNoSymbol(g, new RectangleF(0.5f, 0.5f, size - 1, size - 1), color);
        }

        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr hIcon);
}
