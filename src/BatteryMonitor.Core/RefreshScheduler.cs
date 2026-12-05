namespace BatteryMonitor.Core;

/// <summary>
/// 固定间隔触发刷新。首轮立即执行一次，之后按间隔循环。异常由回调自行处理。
/// </summary>
public sealed class RefreshScheduler : IDisposable
{
    private readonly TimeSpan _interval;
    private readonly Func<CancellationToken, Task> _tick;
    private readonly CancellationTokenSource _cts = new();
    private Task? _loop;

    public RefreshScheduler(TimeSpan interval, Func<CancellationToken, Task> tick)
    {
        _interval = interval;
        _tick = tick;
    }

    public void Start() => _loop ??= RunAsync(_cts.Token);

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        using var timer = new PeriodicTimer(_interval);

        await _tick(cancellationToken).ConfigureAwait(false);

        while (await timer.WaitForNextTickAsync(cancellationToken).ConfigureAwait(false))
        {
            await _tick(cancellationToken).ConfigureAwait(false);
        }
    }

    public void Dispose()
    {
        _cts.Cancel();
        _cts.Dispose();
    }
}
