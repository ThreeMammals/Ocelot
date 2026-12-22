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
    public async Task Should_store_and_get_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1));

        var actual = await _storage.GetAsync(_session.Key);
        Assert.Equal(_session, actual);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_replace_session_with_same_key()
    {
        var replacement = new StickySession(new ServiceHostAndPort("other", 81), DateTime.UtcNow.AddMinutes(2), _session.Key);

        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1));
        await _storage.SetAsync(replacement.Key, replacement, TimeSpan.FromMinutes(1));

        var actual = await _storage.GetAsync(_session.Key);
        Assert.Equal(replacement, actual);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_remove_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1));

        await _storage.RemoveAsync(_session.Key);
        Assert.Null(await _storage.GetAsync(_session.Key));
        await _storage.RemoveAsync(_session.Key);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_not_return_missing_session()
    {
        Assert.Null(await _storage.GetAsync("missing"));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_expire_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(50));

        await Task.Delay(200, CancelMe);

        Assert.Null(await _storage.GetAsync(_session.Key));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_not_store_session_with_non_positive_expiration(int milliseconds)
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(milliseconds));

        Assert.Null(await _storage.GetAsync(_session.Key));
    }
}
