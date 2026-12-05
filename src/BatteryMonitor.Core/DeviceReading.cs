namespace BatteryMonitor.Core;

/// <summary>
/// 一次设备读数。Percent 为 null 表示"没读到"，0 表示"确实 0%"——两者不可互换。
/// </summary>
public sealed record DeviceReading(
    string StableId,
    string Name,
    int? Percent,
    bool? IsCharging,
    DateTimeOffset ObservedAt,
    string Source,
    bool IsConnected,
    DeviceKind Kind);
