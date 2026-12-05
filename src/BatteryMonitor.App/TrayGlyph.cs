using System.Drawing.Drawing2D;

namespace BatteryMonitor.App;

/// <summary>
/// 托盘图标：一节电池的轮廓加正极凸起，不含电量刻度与数字——
/// 图标不表达读数，只表达"这是电量监控"。
/// </summary>
internal static class TrayGlyph
{
    private static readonly Color Ink = Color.FromArgb(168, 168, 168);

    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var body = RoundedRect(new RectangleF(3f, 9f, 22f, 14f), 3.5f);
            using var fill = new SolidBrush(Color.FromArgb(56, Ink));
            using var stroke = new Pen(Ink, 2.4f) { LineJoin = LineJoin.Round };
            using var terminal = new SolidBrush(Ink);

            g.FillPath(fill, body);
            g.DrawPath(stroke, body);
            FillRoundedRect(g, terminal, new RectangleF(26f, 13f, 3f, 6f), 1.2f);
        }

        return Icon.FromHandle(bitmap.GetHicon());
    }

    private static GraphicsPath RoundedRect(RectangleF rect, float radius)
    {
        var path = new GraphicsPath();
        var d = radius * 2f;

        path.AddArc(rect.X, rect.Y, d, d, 180, 90);
        path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
        path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
        path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
        path.CloseFigure();

        return path;
    }

    private static void FillRoundedRect(Graphics g, Brush brush, RectangleF rect, float radius)
    {
        using var path = RoundedRect(rect, radius);
        g.FillPath(brush, path);
    }
}
