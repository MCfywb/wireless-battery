using BatteryMonitor.Core;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;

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

    private static bool ReadBool(DeviceInformation device, string property) =>
        device.Properties.TryGetValue(property, out var raw) && raw is bool value && value;
}
