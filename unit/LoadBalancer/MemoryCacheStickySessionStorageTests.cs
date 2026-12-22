using Microsoft.Extensions.Caching.Memory;
using Ocelot.LoadBalancer;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

[Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
[Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public class MemoryCacheStickySessionStorageTests : UnitTest
{
    private readonly MemoryCacheStickySessionStorage _storage;
    private readonly StickySession _session = new(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

    public MemoryCacheStickySessionStorageTests()
        => _storage = new(new MemoryCache(new MemoryCacheOptions()));

    [Fact]
    public async Task Should_store_and_get_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1), CancelMe);

        var actual = await _storage.GetAsync(_session.Key, CancelMe);
        Assert.Equal(_session, actual);
    }

    [Fact]
    public async Task Should_replace_session_with_same_key()
    {
        var replacement = new StickySession(new ServiceHostAndPort("other", 81), DateTime.UtcNow.AddMinutes(2), _session.Key);

        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1), CancelMe);
        await _storage.SetAsync(replacement.Key, replacement, TimeSpan.FromMinutes(1), CancelMe);

        var actual = await _storage.GetAsync(_session.Key, CancelMe);
        Assert.Equal(replacement, actual);
    }

    [Fact]
    public async Task Should_remove_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMinutes(1), CancelMe);

        await _storage.RemoveAsync(_session.Key, CancelMe);
        Assert.Null(await _storage.GetAsync(_session.Key, CancelMe));
        await _storage.RemoveAsync(_session.Key, CancelMe);
    }

    [Fact]
    public async Task Should_not_return_missing_session()
    {
        Assert.Null(await _storage.GetAsync("missing", CancelMe));
    }

    [Fact]
    public async Task Should_expire_session()
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(50), CancelMe);

        await Task.Delay(200, CancelMe);

        Assert.Null(await _storage.GetAsync(_session.Key, CancelMe));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Should_not_store_session_with_non_positive_expiration(int milliseconds)
    {
        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(milliseconds), CancelMe);

        Assert.Null(await _storage.GetAsync(_session.Key, CancelMe));
    }
}
