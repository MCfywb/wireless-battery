using BatteryMonitor.Core;
using BatteryMonitor.Providers;

namespace BatteryMonitor.App;

internal static class Program
{
    private const string InstanceKey = @"Local\BatteryMonitor.SingleInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        using var mutex = new Mutex(initiallyOwned: true, InstanceKey, out var isFirst);

        if (!isFirst)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        using var tray = new TrayIcon(CreateSources(args));
        Application.Run();
    }

    private static List<IBatterySource> CreateSources(string[] args)
    {
        var sources = new List<IBatterySource>
        {
            new PnpBatterySource(),
        };

#if DEBUG
        if (args.Contains("--demo", StringComparer.Ordinal))
        {
            sources.Add(new DemoBatterySource());
        }
#endif

        return sources;
    }
}
