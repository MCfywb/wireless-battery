using BatteryMonitor.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Radios;

namespace BatteryMonitor.Providers;

/// <summary>
/// 读 Windows 已暴露的蓝牙设备电量（System.Devices.BatteryLife）。
/// 只读：不配对、不发包、不改设备状态。没有该属性的设备返回 Percent = null。
/// </summary>
public sealed class PnpBatterySource : IBatterySource
{
    private const string BatteryLifeProperty = "System.Devices.BatteryLife";
    private const string IsConnectedProperty = "System.Devices.Aep.IsConnected";

    private static readonly string[] RequestedProperties = [BatteryLifeProperty, IsConnectedProperty];

    public string Id => "pnp";

    public async Task<IReadOnlyList<DeviceReading>> ReadAsync(CancellationToken cancellationToken)
    {
        if (!await IsRadioOnAsync(cancellationToken).ConfigureAwait(false))
        {
            // 无线电关闭时，配对的 AssociationEndpoint 仍可能报 IsConnected=true（Windows 缓存）。
            // 此时任何"已连接"读数都不可信，直接不返回设备。
            AppLog.Write("pnp: bluetooth radio off, no readings");
            return [];
        }

        var selector = BluetoothDevice.GetDeviceSelector();

        var devices = await DeviceInformation
            .FindAllAsync(selector, RequestedProperties, DeviceInformationKind.AssociationEndpoint)
            .AsTask(cancellationToken)
            .ConfigureAwait(false);

        var now = DateTimeOffset.Now;
        var readings = new List<DeviceReading>(devices.Count);

        foreach (var device in devices)
        {
            var percent = ReadPercent(device);
            var isConnected = ReadBool(device, IsConnectedProperty);

            // 只保留"有电量"或"当前已连接"的设备：未连接的无关蓝牙设备不进列表。
            if (percent is null && !isConnected)
            {
                continue;
            }

            var name = string.IsNullOrWhiteSpace(device.Name) ? device.Id : device.Name;

            readings.Add(new DeviceReading(
                StableId: device.Id,
                Name: name,
                Percent: percent,
                IsCharging: null,
                ObservedAt: now,
                Source: Id,
                IsConnected: isConnected,
                Kind: DeviceKindGuesser.From(name)));
        }

        return readings;
    }

    private static int? ReadPercent(DeviceInformation device) =>
        device.Properties.TryGetValue(BatteryLifeProperty, out var raw) ? PercentParser.From(raw) : null;

    /// <summary>
    /// 只在无线电确实开启时才信任 AssociationEndpoint 的连接状态。
    /// 拿不到无线电状态时保守取真（宁可信属性，也不隐藏设备），但会留日志。
    /// </summary>
    private static async Task<bool> IsRadioOnAsync(CancellationToken cancellationToken)
    {
        try
        {
            var radios = await Radio.GetRadiosAsync().AsTask(cancellationToken).ConfigureAwait(false);
            var bluetooth = radios.Where(r => r.Kind == RadioKind.Bluetooth).ToList();

            if (bluetooth.Count == 0)
            {
                AppLog.Write("pnp: no bluetooth radio found");
                return false;
            }

            return bluetooth.Any(r => r.State == RadioState.On);
        }
        catch (Exception ex)
        {
            AppLog.Write($"pnp: radio state unknown ({ex.GetType().Name}), trusting device property");
            return true;
        }
    }

    private static bool ReadBool(DeviceInformation device, string property) =>
        device.Properties.TryGetValue(property, out var raw) && raw is bool value && value;
}
