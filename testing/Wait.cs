using System.Diagnostics;

namespace Ocelot.Testing;

public class Wait
{

    private readonly int _milliSeconds;
    public static Wait For(int milliSeconds) => new(milliSeconds);

    private Wait() { }
    private Wait(int milliSeconds)
    {
        _milliSeconds = milliSeconds;
    }

    public bool Until(Func<bool> condition, int delayMs = 100)
    {
        var watcher = Stopwatch.StartNew();
        while (watcher.ElapsedMilliseconds < _milliSeconds)
        {
            if (condition.Invoke())
            {
                watcher.Stop();
                return true;
            }
            Thread.Sleep(delayMs);
        }
        watcher.Stop();
        return false;
    }

    public async Task<bool> UntilAsync(Func<CancellationToken, Task<bool>> condition, CancellationToken token, int delayMs = 100)
    {
        var watcher = Stopwatch.StartNew();
        while (watcher.ElapsedMilliseconds < _milliSeconds)
        {
            if (await condition.Invoke(token))
            {
                watcher.Stop();
                return true;
            }
            await Task.Delay(delayMs, token);
        }
        watcher.Stop();
        return false;
    }

    public static bool Retry(
        Func<int, bool> condition,
        int retryTimes = 3,
        int delayMs = 10,
        Func<int, int>? nextDelay = null)
    {
        ValidateRetryArguments(condition, retryTimes, delayMs);
        int currentDelay = delayMs;

        for (int retry = 1; ; retry++)
        {
            if (condition(retry))
            {
                return true;
            }

            if (retry > retryTimes)
            {
                return false;
            }

            if (retry > 1)
            {
                currentDelay = GetNextDelay(currentDelay, nextDelay);
            }
            Thread.Sleep(currentDelay);
        }
    }

    public static async Task<bool> RetryAsync(
        Func<int, CancellationToken, Task<bool>> condition,
        CancellationToken token = default,
        int retryTimes = 3,
        int delayMs = 10,
        Func<int, int>? nextDelay = null)
    {
        ValidateRetryArguments(condition, retryTimes, delayMs);
        int currentDelay = delayMs;

        for (int retry = 1; ; retry++)
        {
            if (await condition(retry, token))
            {
                return true;
            }

            if (retry > retryTimes)
            {
                return false;
            }

            if (retry > 1)
            {
                currentDelay = GetNextDelay(currentDelay, nextDelay);
            }

            await Task.Delay(currentDelay, token);
        }
    }

    private static int GetNextDelay(int currentDelay, Func<int, int>? nextDelay)
    {
        if (nextDelay is null)
        {
            return currentDelay;
        }

        int result = nextDelay(currentDelay);
        if (result < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(nextDelay), result, "The next delay cannot be negative.");
        }

        return result;
    }

    private static void ValidateRetryArguments(
        Delegate condition,
        int retryTimes,
        int delayMs)
    {
        ArgumentNullException.ThrowIfNull(condition);
        if (retryTimes < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(retryTimes), retryTimes, "The retry count cannot be negative.");
        }

        if (delayMs < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(delayMs), delayMs, "The delay cannot be negative.");
        }
    }
}
