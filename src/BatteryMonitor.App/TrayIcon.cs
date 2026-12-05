using System.Diagnostics;
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

internal sealed class TrayIcon : IDisposable
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(60);
    private static readonly TimeSpan SourceTimeout = TimeSpan.FromSeconds(3);

    private readonly SynchronizationContext _ui = SynchronizationContext.Current!;
    private readonly IReadOnlyList<IBatterySource> _sources;
    private readonly Icon _icon;
    private readonly NotifyIcon _notify;
    private readonly PopoverForm _popover;
    private readonly RefreshScheduler _scheduler;

    public TrayIcon(IReadOnlyList<IBatterySource> sources)
    {
        _sources = sources;
        _icon = TrayGlyph.Create();
        _popover = new PopoverForm();

        var menu = new ContextMenuStrip();
        menu.Items.Add("刷新", null, (_, _) => _ = RefreshAsync(CancellationToken.None));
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

        _scheduler = new RefreshScheduler(RefreshInterval, RefreshAsync);
        _scheduler.Start();
    }

    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        var readings = new List<DeviceReading>();

        foreach (var source in _sources)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            timeout.CancelAfter(SourceTimeout);

            try
            {
                readings.AddRange(await source.ReadAsync(timeout.Token).ConfigureAwait(false));
            }
            catch (OperationCanceledException)
            {
                AppLog.Write($"source {source.Id} timed out");
            }
            catch (Exception ex)
            {
                AppLog.Write($"source {source.Id} failed: {ex.GetType().Name} {ex.Message}");
            }
        }

        var states = ReadingMerger.Merge(readings, DateTimeOffset.Now, RefreshInterval * 3);
        var rows = states.Select(DeviceRowData.From).ToList();

        var detail = string.Join("; ", states.Select(s =>
            $"{s.Name}|{(s.Percent is { } p ? $"{p}%" : "null")}|{(s.IsConnected ? "on" : "off")}"));

        AppLog.Write($"refresh sources={_sources.Count} readings={readings.Count} devices={states.Count} :: {detail}");

        _ui.Post(_ => _popover.SetRows(rows), null);
    }

    private static void OpenLogFolder()
    {
        AppPaths.EnsureLogDirectory();
        Process.Start(new ProcessStartInfo("explorer.exe", AppPaths.LogDirectory) { UseShellExecute = true });
    }

    public void Dispose()
    {
        _scheduler.Dispose();
        _notify.Visible = false;
        _notify.Dispose();
        _icon.Dispose();
        _popover.Dispose();
    }
}
