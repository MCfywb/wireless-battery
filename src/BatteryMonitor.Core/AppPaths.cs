namespace BatteryMonitor.Core;

/// <summary>
/// 本机数据目录。日志与配置都放在这里，不写注册表。
/// </summary>
public static class AppPaths
{
    public static string Root { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BatteryMonitor");

    public static string LogDirectory { get; } = Path.Combine(Root, "logs");

    public static void EnsureLogDirectory() => Directory.CreateDirectory(LogDirectory);
}
