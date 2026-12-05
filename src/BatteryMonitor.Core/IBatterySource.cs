namespace BatteryMonitor.Core;

/// <summary>
/// 只读电量来源。实现约束：无状态、可重入、不向调用方抛异常（失败即不返回该设备）。
/// </summary>
public interface IBatterySource
{
    /// <summary>来源标识，用于日志与合并优先级（"pnp" / "gatt" / "hid"）。</summary>
    string Id { get; }

    Task<IReadOnlyList<DeviceReading>> ReadAsync(CancellationToken cancellationToken);
}
