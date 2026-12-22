using Ocelot.LoadBalancer;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class InMemoryStickySessionStorageTests : UnitTest
{
    private readonly InMemoryStickySessionStorage _storage = new();
    private readonly StickySession _session = new(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_store_and_get_session()
    {
        _storage.SetSession(_session.Key, _session);

        Assert.True(_storage.Contains(_session.Key));
        Assert.Equal(_session, _storage.GetSession(_session.Key));
        Assert.True(_storage.TryGetSession(_session.Key, out var actual));
        Assert.Equal(_session, actual);
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_replace_session_with_same_key()
    {
        var replacement = new StickySession(new ServiceHostAndPort("other", 81), DateTime.UtcNow.AddMinutes(2), _session.Key);

        _storage.SetSession(_session.Key, _session);
        _storage.SetSession(replacement.Key, replacement);

        Assert.Equal(replacement, _storage.GetSession(_session.Key));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_remove_session()
    {
        _storage.SetSession(_session.Key, _session);

        Assert.True(_storage.TryRemove(_session.Key, out var removed));
        Assert.Equal(_session, removed);
        Assert.False(_storage.Contains(_session.Key));
        Assert.False(_storage.TryRemove(_session.Key, out _));
    }

    [Fact]
    [Trait("PR", "1405")]
    [Trait("Feat", "1408")]
    public void Should_return_null_for_missing_session()
    {
        Assert.Null(_storage.GetSession("missing"));
        Assert.False(_storage.TryGetSession("missing", out _));
    }
}
