namespace BatteryMonitor.App;

internal static class Program
{
    private const string InstanceKey = @"Local\BatteryMonitor.SingleInstance";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(initiallyOwned: true, InstanceKey, out var isFirst);

        if (!isFirst)
        {
            return;
        }

        ApplicationConfiguration.Initialize();
        using var tray = new TrayIcon();
        Application.Run();
    }
}
