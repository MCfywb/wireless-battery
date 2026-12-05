namespace BatteryMonitor.Core;

/// <summary>
/// 合并后的设备状态。Percent 原样保留数据层事实，是否显示由界面决定
/// （未连接时界面显示"—"，而不是把旧值当实时值）。
/// </summary>
public sealed record DeviceState(
    string StableId,
    string Name,
    int? Percent,
    bool? IsCharging,
    DateTimeOffset ObservedAt,
    string Source,
    bool IsConnected,
    DeviceKind Kind,
    bool IsStale);
