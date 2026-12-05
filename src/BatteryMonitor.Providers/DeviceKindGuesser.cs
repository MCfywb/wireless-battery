using BatteryMonitor.Core;

namespace BatteryMonitor.Providers;

/// <summary>
/// 仅根据名称与设备类型猜图标归类，不参与任何读取或过滤逻辑。
/// 认不出就返回 Unknown，宁可显示通用图标，也不猜错类型。
/// </summary>
public static class DeviceKindGuesser
{
    private static readonly string[] Headphones = ["tws", "耳机", "headphone", "earbud", "buds"];
    private static readonly string[] Keyboards = ["keyboard", "键盘"];
    private static readonly string[] Mice = ["mouse", "鼠标"];

    public static DeviceKind From(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return DeviceKind.Unknown;
        }

        if (ContainsAny(name, Headphones))
        {
            return DeviceKind.Headphones;
        }

        if (ContainsAny(name, Keyboards))
        {
            return DeviceKind.Keyboard;
        }

        if (ContainsAny(name, Mice))
        {
            return DeviceKind.Mouse;
        }

        return DeviceKind.Unknown;
    }

    private static bool ContainsAny(string name, string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (name.Contains(keyword, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }
}
