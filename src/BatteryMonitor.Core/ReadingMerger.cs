namespace BatteryMonitor.Core;

/// <summary>
/// 把多个来源的读数合并成每个设备一条状态。
/// 规则：按 StableId 分组；数值取优先级最高且非 null 的那条；过期只标记，不清零。
/// </summary>
public static class ReadingMerger
{
    public static IReadOnlyList<string> DefaultPriority { get; } = ["hid", "gatt", "pnp"];

    public static IReadOnlyList<DeviceState> Merge(
        IEnumerable<DeviceReading> readings,
        DateTimeOffset now,
        TimeSpan staleAfter,
        IReadOnlyList<string>? priority = null)
    {
        var order = priority ?? DefaultPriority;
        var states = new List<DeviceState>();

        foreach (var group in readings.GroupBy(r => r.StableId, StringComparer.Ordinal))
        {
            var ordered = group.OrderBy(r => Rank(order, r.Source)).ToList();
            var value = ordered.FirstOrDefault(r => r.Percent is not null) ?? ordered[0];

            states.Add(new DeviceState(
                group.Key,
                value.Name,
                value.Percent,
                value.IsCharging,
                value.ObservedAt,
                value.Source,
                value.IsConnected,
                value.Kind,
                now - value.ObservedAt > staleAfter));
        }

        states.Sort(static (a, b) => string.CompareOrdinal(a.Name, b.Name));
        return states;
    }

    private static int Rank(IReadOnlyList<string> order, string source)
    {
        for (var i = 0; i < order.Count; i++)
        {
            if (string.Equals(order[i], source, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return order.Count;
    }
}
