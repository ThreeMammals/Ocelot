using Ocelot.LoadBalancer;
using Ocelot.Values;

namespace Ocelot.UnitTests.LoadBalancer;

public class InMemoryStickySessionStorageTests : UnitTest
{
    private readonly InMemoryStickySessionStorage _storage = new();
    private readonly StickySession _session = new(new ServiceHostAndPort("host", 80), DateTime.UtcNow.AddMinutes(1), "key");

    [Fact]
    public void Should_store_and_get_session()
    {
        _storage.SetSession(_session.Key, _session);

        _storage.Contains(_session.Key).ShouldBeTrue();
        _storage.GetSession(_session.Key).ShouldBe(_session);
        _storage.TryGetSession(_session.Key, out var actual).ShouldBeTrue();
        actual.ShouldBe(_session);
    }

    [Fact]
    public void Should_replace_session_with_same_key()
    {
        var replacement = new StickySession(new ServiceHostAndPort("other", 81), DateTime.UtcNow.AddMinutes(2), _session.Key);

        _storage.SetSession(_session.Key, _session);
        _storage.SetSession(replacement.Key, replacement);

        _storage.GetSession(_session.Key).ShouldBe(replacement);
    }

    [Fact]
    public void Should_remove_session()
    {
        _storage.SetSession(_session.Key, _session);

        _storage.TryRemove(_session.Key, out var removed).ShouldBeTrue();
        removed.ShouldBe(_session);
        _storage.Contains(_session.Key).ShouldBeFalse();
        _storage.TryRemove(_session.Key, out _).ShouldBeFalse();
    }

    [Fact]
    public void Should_return_null_for_missing_session()
    {
        _storage.GetSession("missing").ShouldBeNull();
        _storage.TryGetSession("missing", out _).ShouldBeFalse();
    }
}
