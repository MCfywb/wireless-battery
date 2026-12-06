namespace BatteryMonitor.Core;

/// <summary>
/// 运行平台下限：Windows 11 24H2（内部版本 26100）。低于此版本不启动。
/// </summary>
public static class PlatformRequirement
{
    public const int Major = 10;
    public const int Minor = 0;
    public const int Build = 26100;

    public const string Description = "Windows 11 24H2（10.0.26100）或更高";

    public static bool IsSupported(int build) => build >= Build;
}
