namespace BatteryMonitor.Core;

/// <summary>
/// 单文件滚动日志。日志失败绝不影响读数。
/// </summary>
public static class AppLog
{
    private const long MaxBytes = 1_048_576;

    private static readonly object Gate = new();

    public static void Write(string message)
    {
        try
        {
            AppPaths.EnsureLogDirectory();

            var path = Path.Combine(AppPaths.LogDirectory, "battery-monitor.log");
            var file = new FileInfo(path);

            lock (Gate)
            {
                if (file.Exists && file.Length > MaxBytes)
                {
                    file.Delete();
                }

                File.AppendAllText(path, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss} {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // 日志写不进去也要继续显示电量
        }
    }
}
