using BatteryMonitor.Core;
using BatteryMonitor.Providers;

namespace BatteryMonitor.App;

internal static class Program
{
    private const string InstanceKey = @"Local\BatteryMonitor.SingleInstance";

    [STAThread]
    private static void Main(string[] args)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(
                PlatformRequirement.Major,
                PlatformRequirement.Minor,
                PlatformRequirement.Build))
        {
            MessageBox.Show(
                $"需要 {PlatformRequirement.Description}。当前系统 {Environment.OSVersion.Version}。",
                "BatteryMonitor",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            return;
        }

        using var mutex = new Mutex(initiallyOwned: true, InstanceKey, out var isFirst);

        if (!isFirst)
        {
            return;
        }

        ApplicationConfiguration.Initialize();

#if DEBUG
        var shotIndex = Array.IndexOf(args, "--shot");
        if (shotIndex >= 0)
        {
            var target = shotIndex + 1 < args.Length ? args[shotIndex + 1] : AppPaths.Root;
            RenderProbe.Run(target);
            return;
        }

        if (args.Contains("--diagnose", StringComparer.Ordinal))
        {
            foreach (var line in RuntimeInventory.DescribeAsync(CancellationToken.None).GetAwaiter().GetResult())
            {
                AppLog.Write(line);
            }

            return;
        }
#endif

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
