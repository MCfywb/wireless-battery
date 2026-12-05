using System.Diagnostics;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

internal sealed class TrayIcon : IDisposable
{
    private readonly Icon _icon;
    private readonly NotifyIcon _notify;
    private readonly PopoverForm _popover;

    public TrayIcon()
    {
        _icon = TrayGlyph.Create();
        _popover = new PopoverForm();

        var menu = new ContextMenuStrip();
        menu.Items.Add("刷新", null, (_, _) => Refresh());
        menu.Items.Add("打开日志文件夹", null, (_, _) => OpenLogFolder());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => Application.Exit());

        _notify = new NotifyIcon
        {
            Icon = _icon,
            Text = "BatteryMonitor",
            Visible = true,
            ContextMenuStrip = menu,
        };

        _notify.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                _popover.ToggleAt(Cursor.Position);
            }
        };

        Refresh();
    }

    private void Refresh() => _popover.SetRows([]);

    private static void OpenLogFolder()
    {
        AppPaths.EnsureLogDirectory();
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.LogDirectory) { UseShellExecute = true });
    }

    public void Dispose()
    {
        _notify.Visible = false;
        _notify.Dispose();
        _icon.Dispose();
        _popover.Dispose();
    }
}
