#if DEBUG
using BatteryMonitor.Core;

namespace BatteryMonitor.App;

/// <summary>
/// 演示数据源：只在 Debug 构建且带 --demo 参数时注册，用于验证界面三态。
/// Release 构建中不存在，因此不可能把假电量显示给用户。
/// </summary>
internal sealed class DemoBatterySource : IBatterySource
{
    public string Id => "demo";

    public Task<IReadOnlyList<DeviceReading>> ReadAsync(CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.Now;

        IReadOnlyList<DeviceReading> readings =
        [
            new("demo:1", "vivo TWS 3i", 72, false, now, Id, true, DeviceKind.Headphones),
            new("demo:2", "iQOO TWS 2", null, null, now, Id, true, DeviceKind.Headphones),
            new("demo:3", "VALKYRIE M1", 0, false, now, Id, true, DeviceKind.Mouse),
            new("demo:4", "AULA F87 Pro", 45, true, now.AddMinutes(-10), Id, true, DeviceKind.Keyboard),
            new("demo:5", "已断开的鼠标", 80, false, now, Id, false, DeviceKind.Mouse),
        ];

        return Task.FromResult(readings);
    }
}
#endif
