using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Ocelot.LoadBalancer;
using Ocelot.Values;
using System.Text;

namespace Ocelot.UnitTests.LoadBalancer;

[Trait("PR", "1405")] // https://github.com/ThreeMammals/Ocelot/pull/1405
[Trait("Feat", "1408")] // https://github.com/ThreeMammals/Ocelot/issues/1408
[Trait("Release", "26.0.0")] // https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
public class DistributedCacheStickySessionStorageTests : UnitTest
{
    private const string CacheKey = "Ocelot:StickySession:key";
    private readonly Mock<IDistributedCache> _cache = new();
    private readonly DistributedCacheStickySessionStorage _storage;
    private readonly StickySession _session = new(
        new ServiceHostAndPort("host", 8080, "https"),
        DateTime.UtcNow.AddMinutes(1),
        "key");

    public DistributedCacheStickySessionStorageTests()
        => _storage = new(_cache.Object);

    [Fact]
    public async Task Should_store_serialized_session_with_expiration()
    {
        var expiration = TimeSpan.FromMinutes(1);
        byte[] stored = null;
        DistributedCacheEntryOptions options = null;
        _cache.Setup(x => x.SetAsync(CacheKey, It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((_, value, cacheOptions, _) =>
            {
                stored = value;
                options = cacheOptions;
            })
            .Returns(Task.CompletedTask);

        await _storage.SetAsync(_session.Key, _session, expiration, CancelMe);

        var payload = JObject.Parse(Encoding.UTF8.GetString(stored));
        Assert.Equal("host", payload.Value<string>("Host"));
        Assert.Equal(8080, payload.Value<int>("Port"));
        Assert.Equal("https", payload.Value<string>("Scheme"));
        Assert.Equal(_session.Expiry, payload.Value<DateTime>("ExpiryUtc"));
        Assert.Equal(expiration, options.AbsoluteExpirationRelativeToNow);
    }

    [Fact]
    public async Task Should_deserialize_stored_session()
    {
        var json = JsonConvert.SerializeObject(new
        {
            Host = _session.HostAndPort.DownstreamHost,
            Port = _session.HostAndPort.DownstreamPort,
            Scheme = _session.HostAndPort.Scheme,
            ExpiryUtc = _session.Expiry,
        });
        _cache.Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes(json));

        var actual = await _storage.GetAsync(_session.Key, CancelMe);

        Assert.NotNull(actual);
        Assert.Equal(_session.Key, actual.Key);
        Assert.Equal(_session.Expiry, actual.Expiry);
        Assert.Equal(_session.HostAndPort.DownstreamHost, actual.HostAndPort.DownstreamHost);
        Assert.Equal(_session.HostAndPort.DownstreamPort, actual.HostAndPort.DownstreamPort);
        Assert.Equal(_session.HostAndPort.Scheme, actual.HostAndPort.Scheme);
    }

    [Fact]
    public async Task Should_return_null_for_missing_session()
    {
        _cache.Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[])null);

        var actual = await _storage.GetAsync(_session.Key, CancelMe);

        Assert.Null(actual);
    }

    [Fact]
    public async Task Should_remove_session()
    {
        _cache.Setup(x => x.RemoveAsync(CacheKey, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _storage.RemoveAsync(_session.Key, CancelMe);

        _cache.Verify(x => x.RemoveAsync(CacheKey, CancelMe),
            Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Should_remove_session_with_non_positive_expiration(int milliseconds)
    {
        _cache.Setup(x => x.RemoveAsync(CacheKey, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(milliseconds), CancelMe);

        _cache.Verify(x => x.RemoveAsync(CacheKey, CancelMe),
            Times.Once);
        _cache.Verify(
            x => x.SetAsync(It.IsAny<string>(), It.IsAny<byte[]>(), It.IsAny<DistributedCacheEntryOptions>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Should_throw_for_malformed_session()
    {
        _cache.Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes("{invalid-json"));

        await Assert.ThrowsAsync<JsonReaderException>(
            () => _storage.GetAsync(_session.Key, CancelMe));
    }

    [Fact]
    public async Task GetAsync_DeserializedPayloadIsNull_ReturnsNull()
    {
        _cache.Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes("null"));

        StickySession actual = await _storage.GetAsync(_session.Key, CancelMe);

        Assert.Null(actual);
    }
}
