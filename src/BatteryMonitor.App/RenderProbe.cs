#if DEBUG
using System.Drawing.Imaging;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>
/// 仅 Debug 构建：把弹层的两种状态离屏渲染成 PNG，用于在没有肉眼可看的环境中核对布局。
/// 不影响 Release，也不写任何配置。
/// </summary>
internal static class RenderProbe
{
    public static void Run(string outputDirectory)
    {
        Directory.CreateDirectory(outputDirectory);

        using var form = new PopoverForm();

        form.SetRows([]);
        Capture(form, Path.Combine(outputDirectory, "popover-empty.png"));

        form.SetRows(Rows());
        Capture(form, Path.Combine(outputDirectory, "popover-rows.png"));
    }

    private static List<DeviceRowData> Rows()
    {
        var now = DateTimeOffset.Now;

        IReadOnlyList<DeviceReading> readings =
        [
            new("demo:1", "vivo TWS 3i", 72, false, now, "demo", true, DeviceKind.Headphones),
            new("demo:2", "iQOO TWS 2", null, null, now, "demo", true, DeviceKind.Headphones),
            new("demo:3", "VALKYRIE M1", 0, false, now, "demo", true, DeviceKind.Mouse),
            new("demo:4", "AULA F87 Pro", 45, true, now.AddMinutes(-10), "demo", true, DeviceKind.Keyboard),
            new("demo:5", "已断开的鼠标", 80, false, now, "demo", false, DeviceKind.Mouse),
        ];

        var states = ReadingMerger.Merge(readings, now, TimeSpan.FromMinutes(3));
        return states.Select(DeviceRowData.From).ToList();
    }

    private static void Capture(Form form, string path)
    {
        form.Location = new Point(-4000, -4000);
        form.Show();
        Application.DoEvents();

        using var bitmap = new Bitmap(form.Width, form.Height);
        form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.Size));
        bitmap.Save(path, ImageFormat.Png);

        form.Hide();
    }
}
#endif
