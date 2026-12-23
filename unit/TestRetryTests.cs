namespace Ocelot.UnitTests;

[Trait("Bug", "2453")] // https://github.com/ThreeMammals/Ocelot/issues/2453
[Trait("PR", "2459")] // https://github.com/ThreeMammals/Ocelot/pull/2459
public sealed class TestRetryTests : UnitTest
{
    [Fact]
    public void WithWaitStrategy_WhenConditionEventuallySucceeds_RetriesWithIncreasingDelay()
    {
        // Arrange
        int attempts = 0;
        var steps = new List<int>();
        var previousDelays = new List<int>();

        // Act
        var result = TestRetry.WithWaitStrategy(
            step =>
            {
                steps.Add(step);
                return ++attempts == 4;
            },
            retryTimes: 3,
            waitTime: 1,
            waitTimeStrategy: delay =>
            {
                previousDelays.Add(delay);
                return delay * 2;
            });

        // Assert
        Assert.True(result);
        Assert.Equal(4, attempts);
        Assert.Equal(new[] { 1, 2, 3, 4 }, steps);
        Assert.Equal(new[] { 1, 2 }, previousDelays);
    }

    [Fact]
    public void WithWaitStrategy_WhenRetriesAreExhausted_ReturnsFalse()
    {
        // Arrange
        int attempts = 0;

        // Act
        var result = TestRetry.WithWaitStrategy(
            _ => ++attempts > 4,
            retryTimes: 3,
            waitTime: 0,
            waitTimeStrategy: _ => 0);

        // Assert
        Assert.False(result);
        Assert.Equal(4, attempts);
    }

    [Fact]
    public async Task WithWaitStrategyAsync_WhenConditionEventuallySucceeds_RetriesWithIncreasingDelay()
    {
        // Arrange
        int attempts = 0;
        var steps = new List<int>();
        var previousDelays = new List<int>();

        // Act
        var result = await TestRetry.WithWaitStrategyAsync(
            (step, _) =>
            {
                steps.Add(step);
                return Task.FromResult(++attempts == 4);
            },
            retryTimes: 3,
            waitTime: 1,
            waitTimeStrategy: delay =>
            {
                previousDelays.Add(delay);
                return delay * 2;
            },
            token: CancelMe);

        // Assert
        Assert.True(result);
        Assert.Equal(4, attempts);
        Assert.Equal(new[] { 1, 2, 3, 4 }, steps);
        Assert.Equal(new[] { 1, 2 }, previousDelays);
    }

    [Fact]
    public async Task WithWaitStrategyAsync_WhenRetriesAreExhausted_ReturnsFalse()
    {
        // Arrange
        int attempts = 0;

        // Act
        var result = await TestRetry.WithWaitStrategyAsync(
            (_, _) => Task.FromResult(++attempts > 4),
            retryTimes: 3,
            waitTime: 0,
            waitTimeStrategy: _ => 0,
            token: CancelMe);

        // Assert
        Assert.False(result);
        Assert.Equal(4, attempts);
    }
}
