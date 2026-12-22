using Microsoft.Extensions.Caching.Memory;
using Ocelot.LoadBalancer;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class MemoryCacheStickySessionStorageTests : UnitTest
{
    private readonly MemoryCacheStickySessionStorage _storage;
    private readonly StickySession _session = new(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

    public MemoryCacheStickySessionStorageTests()
        => _storage = new(new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_store_and_get_session()
    {
        _storage.SetSession(_session.Key, _session, TimeSpan.FromMinutes(1));

        Assert.True(_storage.TryGetSession(_session.Key, out var actual));
        Assert.Equal(_session, actual);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_replace_session_with_same_key()
    {
        var replacement = new StickySession(new ServiceHostAndPort("other", 81), DateTime.UtcNow.AddMinutes(2), _session.Key);

        _storage.SetSession(_session.Key, _session, TimeSpan.FromMinutes(1));
        _storage.SetSession(replacement.Key, replacement, TimeSpan.FromMinutes(1));

        Assert.True(_storage.TryGetSession(_session.Key, out var actual));
        Assert.Equal(replacement, actual);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_remove_session()
    {
        _storage.SetSession(_session.Key, _session, TimeSpan.FromMinutes(1));

        Assert.True(_storage.TryRemove(_session.Key, out var removed));
        Assert.Equal(_session, removed);
        Assert.False(_storage.TryGetSession(_session.Key, out _));
        Assert.False(_storage.TryRemove(_session.Key, out _));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_not_return_missing_session()
    {
        Assert.False(_storage.TryGetSession("missing", out _));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_expire_session()
    {
        _storage.SetSession(_session.Key, _session, TimeSpan.FromMilliseconds(50));

        Thread.Sleep(200);

        Assert.False(_storage.TryGetSession(_session.Key, out _));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_not_store_session_with_non_positive_expiration(int milliseconds)
    {
        _storage.SetSession(_session.Key, _session, TimeSpan.FromMilliseconds(milliseconds));

        Assert.False(_storage.TryGetSession(_session.Key, out _));
    }
}
