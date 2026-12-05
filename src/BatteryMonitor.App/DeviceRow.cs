using System.Drawing.Drawing2D;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>弹层里的一行。只有名称与值两个文本元素。</summary>
internal sealed record DeviceRowData(
    string Name,
    int? Percent,
    bool? IsCharging,
    bool IsConnected,
    bool IsStale,
    DeviceKind Kind)
{
    /// <summary>未连接时不显示数值：旧值不是实时值，显示它等于撒谎。</summary>
    public static DeviceRowData From(DeviceState state) => new(
        state.Name,
        state.IsConnected ? state.Percent : null,
        state.IsCharging,
        state.IsConnected,
        state.IsStale,
        state.Kind);
}

internal static class DeviceRow
{
    public static void Draw(Graphics g, Rectangle row, DeviceRowData data)
    {
        var opacity = !data.IsConnected
            ? Theme.OpacityDisconnected
            : data.IsStale
                ? Theme.OpacityStale
                : Theme.OpacityConnected;

        using var nameBrush = new SolidBrush(Theme.Alpha(Theme.Text, opacity));
        using var valueBrush = new SolidBrush(Theme.Alpha(Theme.Text, opacity));
        using var iconPen = new Pen(Theme.Alpha(Theme.Text, opacity * 0.9f), 1.2f)
        {
            LineJoin = LineJoin.Round,
        };

        var iconRect = new Rectangle(
            row.Left,
            row.Top + (row.Height - Theme.IconSize) / 2,
            Theme.IconSize,
            Theme.IconSize);

        DrawIcon(g, iconPen, iconRect, data.Kind);

        using var alignCenter = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.EllipsisCharacter,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        var nameRect = new RectangleF(
            iconRect.Right + 8,
            row.Top,
            row.Width - Theme.IconSize - 8 - Theme.ValueWidth,
            row.Height);

        g.DrawString(data.Name, Theme.NameFont, nameBrush, nameRect, alignCenter);

        var valueRect = new RectangleF(
            row.Right - Theme.ValueWidth,
            row.Top,
            Theme.ValueWidth,
            row.Height);

        using var alignRight = new StringFormat
        {
            LineAlignment = StringAlignment.Center,
            Alignment = StringAlignment.Far,
            Trimming = StringTrimming.None,
            FormatFlags = StringFormatFlags.NoWrap,
        };

        g.DrawString(FormatValue(data.Percent), Theme.NameFont, valueBrush, valueRect, alignRight);

        if (data.IsCharging == true)
        {
            DrawBolt(g, valueRect.Left - 8, row.Top + row.Height / 2f, nameBrush);
        }
    }

    private static string FormatValue(int? percent) =>
        percent is { } value ? $"{value}%" : "—";

    private static void DrawIcon(Graphics g, Pen pen, Rectangle box, DeviceKind kind)
    {
        switch (kind)
        {
            case DeviceKind.Headphones:
                g.DrawArc(pen, box.Left + 1, box.Top + 2, box.Width - 2, box.Height - 2, 180, 180);
                g.DrawRectangle(pen, box.Left + 1, box.Top + box.Height / 2 - 2, 3, 5);
                g.DrawRectangle(pen, box.Right - 4, box.Top + box.Height / 2 - 2, 3, 5);
                break;

            case DeviceKind.Mouse:
                g.DrawRectangle(pen, box.Left + 4, box.Top, box.Width - 8, box.Height - 1);
                g.DrawLine(pen, box.Left + box.Width / 2, box.Top + 2, box.Left + box.Width / 2, box.Top + 6);
                break;

            case DeviceKind.Keyboard:
                g.DrawRectangle(pen, box.Left, box.Top + 3, box.Width - 1, box.Height - 6);
                g.DrawLine(pen, box.Left + 3, box.Top + box.Height - 6, box.Right - 4, box.Top + box.Height - 6);
                break;

            default:
                g.DrawRectangle(pen, box.Left + 2, box.Top + 2, box.Width - 5, box.Height - 5);
                break;
        }
    }

    private static void DrawBolt(Graphics g, float right, float centerY, Brush brush)
    {
        var points = new[]
        {
            new PointF(right, centerY - 5),
            new PointF(right + 4, centerY - 5),
            new PointF(right + 1, centerY),
            new PointF(right + 4, centerY),
            new PointF(right - 1, centerY + 6),
            new PointF(right + 1, centerY + 1),
            new PointF(right - 2, centerY + 1),
        };

        g.FillPolygon(brush, points);
    }
}
