namespace BatteryMonitor.Providers;

/// <summary>
/// 把设备属性里的原始值转成 0–100 的百分比。超出范围一律返回 null——
/// 宁可显示"—"，也不把 255 之类哨兵值当成电量。
/// </summary>
public static class PercentParser
{
    public static int? From(object? value) => value switch
    {
        byte b => InRange(b),
        sbyte sb => InRange(sb),
        short s => InRange(s),
        ushort us => InRange(us),
        int i => InRange(i),
        uint u => InRange(u),
        long l => InRange(l),
        _ => null,
    };

    private static int? InRange(long value) => value is >= 0 and <= 100 ? (int)value : null;
}
