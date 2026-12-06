using System.Globalization;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.HumanInterfaceDevice;
using Windows.Devices.Radios;

namespace BatteryMonitor.Providers;

/// <summary>
/// 只读诊断：把蓝牙无线电状态、已配对端点、HID 设备清单变成若干行文本。
/// 只用于排查，不参与电量读取，也不改任何设备状态。
/// </summary>
public static class RuntimeInventory
{
    private const string HidInterfaceSelector =
        "System.Devices.InterfaceClassGuid:=\"{4D1E55B2-F16F-11CF-88CB-001111000030}\"";

    private static readonly string[] HidProperties =
    [
        "System.Devices.Manufacturer",
        "System.Devices.ModelName",
        "System.Devices.BatteryLife",
        "System.Devices.DeviceInstanceId",
    ];

    public static async Task<IReadOnlyList<string>> DescribeAsync(CancellationToken cancellationToken)
    {
        var lines = new List<string>();

        await DescribeBluetoothAsync(lines, cancellationToken).ConfigureAwait(false);
        await DescribeHidAsync(lines, cancellationToken).ConfigureAwait(false);

        return lines;
    }

    private static async Task DescribeBluetoothAsync(List<string> lines, CancellationToken cancellationToken)
    {
        try
        {
            var adapter = await BluetoothAdapter.GetDefaultAsync().AsTask(cancellationToken).ConfigureAwait(false);
            lines.Add($"bt.adapter={(adapter is null ? "null" : adapter.BluetoothAddress.ToString("X", CultureInfo.InvariantCulture))}");
        }
        catch (Exception ex)
        {
            lines.Add($"bt.adapter=error:{ex.GetType().Name}");
        }

        try
        {
            var radios = await Radio.GetRadiosAsync().AsTask(cancellationToken).ConfigureAwait(false);
            var bluetooth = radios.Where(r => r.Kind == RadioKind.Bluetooth).Select(r => r.State.ToString()).ToList();
            lines.Add($"bt.radio={(bluetooth.Count == 0 ? "none" : string.Join(",", bluetooth))}");
        }
        catch (Exception ex)
        {
            lines.Add($"bt.radio=error:{ex.GetType().Name}");
        }

        try
        {
            var endpoints = await DeviceInformation
                .FindAllAsync(
                    BluetoothDevice.GetDeviceSelector(),
                    ["System.Devices.Aep.IsConnected", "System.Devices.BatteryLife"],
                    DeviceInformationKind.AssociationEndpoint)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            lines.Add($"bt.aep={endpoints.Count}");

            foreach (var endpoint in endpoints)
            {
                endpoint.Properties.TryGetValue("System.Devices.Aep.IsConnected", out var connected);
                endpoint.Properties.TryGetValue("System.Devices.BatteryLife", out var battery);
                lines.Add($"bt.aep.item name={endpoint.Name} connected={connected ?? "null"} battery={battery ?? "null"}");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"bt.aep=error:{ex.GetType().Name}");
        }
    }

    private static async Task DescribeHidAsync(List<string> lines, CancellationToken cancellationToken)
    {
        try
        {
            var batteryCapable = await DeviceInformation
                .FindAllAsync(HidDevice.GetDeviceSelector(0x06, 0x20), null, DeviceInformationKind.Device)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            var batteryIds = batteryCapable.Select(d => d.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);
            lines.Add($"hid.batteryUsage={batteryIds.Count}");

            var all = await DeviceInformation
                .FindAllAsync(HidInterfaceSelector, HidProperties, DeviceInformationKind.DeviceInterface)
                .AsTask(cancellationToken)
                .ConfigureAwait(false);

            lines.Add($"hid.all={all.Count}");

            foreach (var device in all)
            {
                device.Properties.TryGetValue("System.Devices.DeviceInstanceId", out var instanceId);
                device.Properties.TryGetValue("System.Devices.BatteryLife", out var battery);

                lines.Add(
                    $"hid.item instance={instanceId ?? "null"} battery={battery ?? "null"} " +
                    $"batterySelector={batteryIds.Contains(device.Id)}");
            }
        }
        catch (Exception ex)
        {
            lines.Add($"hid=error:{ex.GetType().Name}");
        }
    }
}
