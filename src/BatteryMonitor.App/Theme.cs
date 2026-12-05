using System.Drawing.Text;

namespace BatteryMonitor.App;

/// <summary>
/// 全部视觉常量集中在此。界面里不出现散落的字号、间距与颜色。
/// </summary>
internal static class Theme
{
    public const int PopoverWidth = 320;
    public const int RowHeight = 44;
    public const int Pad = 12;
    public const int IconSize = 16;
    public const int ValueWidth = 56;

    public const float OpacityConnected = 1f;
    public const float OpacityStale = 0.55f;
    public const float OpacityDisconnected = 0.45f;

    public static readonly Color Canvas = SystemColors.Window;
    public static readonly Color Text = SystemColors.WindowText;
    public static readonly Color Meta = Alpha(SystemColors.WindowText, 0.60f);
    public static readonly Color Hover = Alpha(SystemColors.WindowText, 0.04f);

    public static readonly Font NameFont = CreateFont(13f);
    public static readonly Font MetaFont = CreateFont(11f);

    public static Color Alpha(Color color, float alpha) =>
        Color.FromArgb((int)Math.Round(255 * Math.Clamp(alpha, 0f, 1f)), color.R, color.G, color.B);

    private static Font CreateFont(float size)
    {
        var preferred = new[] { "Segoe UI Variable Text", "Segoe UI" };
        var installed = new InstalledFontCollection().Families;
        foreach (var name in preferred)
        {
            if (installed.Any(f => string.Equals(f.Name, name, StringComparison.OrdinalIgnoreCase)))
            {
                return new Font(name, size);
            }
        }

        return new Font(SystemFonts.DefaultFont.FontFamily, size);
    }
}
