using Microsoft.Extensions.Caching.Distributed;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Ocelot.LoadBalancer;
using Ocelot.Values;
using System.Text;

namespace Ocelot.UnitTests.LoadBalancer;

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
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_store_serialized_session_with_expiration()
    {
        var expiration = TimeSpan.FromMinutes(1);
        byte[] stored = null;
        DistributedCacheEntryOptions options = null;
        _cache
            .Setup(x => x.SetAsync(
                CacheKey,
                It.IsAny<byte[]>(),
                It.IsAny<DistributedCacheEntryOptions>(),
                It.IsAny<CancellationToken>()))
            .Callback<string, byte[], DistributedCacheEntryOptions, CancellationToken>((_, value, cacheOptions, _) =>
            {
                stored = value;
                options = cacheOptions;
            })
            .Returns(Task.CompletedTask);

        await _storage.SetAsync(_session.Key, _session, expiration, CancelMe);

        var payload = JObject.Parse(Encoding.UTF8.GetString(stored));
        payload.Value<string>("Host").ShouldBe("host");
        payload.Value<int>("Port").ShouldBe(8080);
        payload.Value<string>("Scheme").ShouldBe("https");
        payload.Value<DateTime>("ExpiryUtc").ShouldBe(_session.Expiry);
        options.AbsoluteExpirationRelativeToNow.ShouldBe(expiration);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_deserialize_stored_session()
    {
        var json = JsonConvert.SerializeObject(new
        {
            Host = _session.HostAndPort.DownstreamHost,
            Port = _session.HostAndPort.DownstreamPort,
            Scheme = _session.HostAndPort.Scheme,
            ExpiryUtc = _session.Expiry,
        });
        _cache
            .Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes(json));

        var actual = await _storage.GetAsync(_session.Key, CancelMe);

        actual.ShouldNotBeNull();
        actual.Key.ShouldBe(_session.Key);
        actual.Expiry.ShouldBe(_session.Expiry);
        actual.HostAndPort.DownstreamHost.ShouldBe(_session.HostAndPort.DownstreamHost);
        actual.HostAndPort.DownstreamPort.ShouldBe(_session.HostAndPort.DownstreamPort);
        actual.HostAndPort.Scheme.ShouldBe(_session.HostAndPort.Scheme);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_return_null_for_missing_session()
    {
        _cache
            .Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync((byte[])null);

        var actual = await _storage.GetAsync(_session.Key, CancelMe);

        actual.ShouldBeNull();
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_remove_session()
    {
        _cache
            .Setup(x => x.RemoveAsync(CacheKey, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _storage.RemoveAsync(_session.Key, CancelMe);

        _cache.Verify(x => x.RemoveAsync(CacheKey, CancelMe), Times.Once);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_remove_session_with_non_positive_expiration(int milliseconds)
    {
        _cache
            .Setup(x => x.RemoveAsync(CacheKey, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _storage.SetAsync(_session.Key, _session, TimeSpan.FromMilliseconds(milliseconds), CancelMe);

        _cache.Verify(x => x.RemoveAsync(CacheKey, CancelMe), Times.Once);
        _cache.Verify(x => x.SetAsync(
            It.IsAny<string>(),
            It.IsAny<byte[]>(),
            It.IsAny<DistributedCacheEntryOptions>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public async Task Should_throw_for_malformed_session()
    {
        _cache
            .Setup(x => x.GetAsync(CacheKey, It.IsAny<CancellationToken>()))
            .ReturnsAsync(Encoding.UTF8.GetBytes("{invalid-json"));

        await Assert.ThrowsAsync<JsonReaderException>(
            () => _storage.GetAsync(_session.Key, CancelMe));
    }
}
