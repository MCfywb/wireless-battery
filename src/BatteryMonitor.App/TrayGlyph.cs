using System.Drawing.Drawing2D;

namespace BatteryMonitor.App;

/// <summary>
/// 托盘图标：单色电池轮廓，不显示百分比。中性灰占位，M0.5 换成正式图标。
/// </summary>
internal static class TrayGlyph
{
    private static readonly Color Stroke = Color.FromArgb(150, 150, 150);

    public static Icon Create()
    {
        using var bitmap = new Bitmap(32, 32);
        using (var g = Graphics.FromImage(bitmap))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.Clear(Color.Transparent);

            using var pen = new Pen(Stroke, 2.6f) { LineJoin = LineJoin.Round };
            using var path = new GraphicsPath();

            path.AddArc(5, 10, 5, 5, 90, 90);
            path.AddArc(21, 10, 5, 5, 0, 90);
            path.AddArc(21, 17, 5, 5, 270, 90);
            path.AddArc(5, 17, 5, 5, 180, 90);
            path.CloseFigure();

            g.DrawPath(pen, path);
            g.DrawRectangle(pen, 26, 14, 3, 5);
        }

        return Icon.FromHandle(bitmap.GetHicon());
    }
}
