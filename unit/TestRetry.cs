using Ocelot.Infrastructure.DesignPatterns;
using Ocelot.Logging;

namespace Ocelot.UnitTests;

public static class TestRetry
{
    private const int DefaultRetryTimes = 3;
    private const int DefaultWaitTimeMilliseconds = 10;

    public static TResult NoWait<TResult>(
        Func<TResult> operation,
        Predicate<TResult> predicate = null,
        int retryTimes = Retry.DefaultRetryTimes,
        IOcelotLogger logger = null)
        => Retry.Operation(operation, predicate, retryTimes, 0, logger);

    public static Task<TResult> NoWaitAsync<TResult>(
        Func<Task<TResult>> operation,
        Predicate<TResult> predicate = null,
        int retryTimes = Retry.DefaultRetryTimes,
        IOcelotLogger logger = null)
        => Retry.OperationAsync(operation, predicate, retryTimes, 0, logger);

    public static bool WithProgressiveWait(
        Func<int, bool> condition,
        int retryTimes = DefaultRetryTimes,
        int waitTime = DefaultWaitTimeMilliseconds,
        Func<int, int> waitTimeStrategy = null)
        => Wait.Retry(
            condition,
            retryTimes,
            waitTime,
            waitTimeStrategy ?? (static milliseconds => checked(milliseconds * 2)));

    public static Task<bool> WithProgressiveWaitAsync(
        Func<int, CancellationToken, Task<bool>> condition,
        int retryTimes = DefaultRetryTimes,
        int waitTime = DefaultWaitTimeMilliseconds,
        Func<int, int> waitTimeStrategy = null,
        CancellationToken token = default)
    {
        return Wait.RetryAsync(
            condition,
            token,
            retryTimes,
            waitTime,
            waitTimeStrategy ?? (static milliseconds => checked(milliseconds * 2)));
    }
}
