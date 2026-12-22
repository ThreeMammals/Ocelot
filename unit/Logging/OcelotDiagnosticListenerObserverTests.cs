using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Ocelot.Logging;
using System.Diagnostics;

namespace Ocelot.UnitTests.Logging;

[Trait("Feat", "2431")] // https://github.com/ThreeMammals/Ocelot/issues/2431
[Trait("PR", "2432")] // https://github.com/ThreeMammals/Ocelot/pull/2432
public class OcelotDiagnosticListenerObserverTests : UnitTest
{
    private const string MiddlewareStarting = OcelotDiagnosticListenerObserver.MiddlewareStarting;
    private const string MiddlewareException = OcelotDiagnosticListenerObserver.MiddlewareException;
    private const string MiddlewareFinished = OcelotDiagnosticListenerObserver.MiddlewareFinished;

    private readonly OcelotDiagnosticListener _listener;
    private readonly Mock<IOcelotLogger> _logger;
    private readonly DefaultHttpContext _httpContext;

    public OcelotDiagnosticListenerObserverTests()
    {
        _httpContext = new DefaultHttpContext();
        var factory = new Mock<IOcelotLoggerFactory>();
        _logger = new Mock<IOcelotLogger>();
        factory.Setup(x => x.CreateLogger<OcelotDiagnosticListener>()).Returns(_logger.Object);
        _listener = new OcelotDiagnosticListener(factory.Object, new ServiceCollection().BuildServiceProvider());
    }

    [Fact]
    public void Should_dispatch_middleware_analysis_events()
    {
        // Arrange
        const string name = "name";
        var exception = new Exception("oh no");
        var diagnosticListener = new DiagnosticListener("OcelotTest");
        using var subscription = diagnosticListener.Subscribe(
            new OcelotDiagnosticListenerObserver(_listener),
            OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent);

        // Act
        diagnosticListener.Write(MiddlewareStarting, new { name, httpContext = _httpContext, instanceId = Guid.NewGuid(), timestamp = 1L });
        diagnosticListener.Write(MiddlewareException, new { name, httpContext = _httpContext, instanceId = Guid.NewGuid(), timestamp = 2L, duration = 1L, exception });
        diagnosticListener.Write(MiddlewareFinished, new { name, httpContext = _httpContext, instanceId = Guid.NewGuid(), timestamp = 3L, duration = 2L });

        // Assert
        _logger.Verify(x => x.LogTrace(It.Is<Func<string>>(c => c.Invoke() == $"MiddlewareStarting: {name}; {_httpContext.Request.Path}")));
        _logger.Verify(x => x.LogTrace(It.Is<Func<string>>(c => c.Invoke() == $"MiddlewareException: {name}; {exception.Message};")));
        _logger.Verify(x => x.LogTrace(It.Is<Func<string>>(c => c.Invoke() == $"MiddlewareFinished: {name}; {_httpContext.Response.StatusCode}")));
    }

    [Fact]
    public void Should_filter_to_middleware_analysis_event_names()
    {
        // Arrange, Act, Assert
        Assert.True(
            OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent(MiddlewareStarting));
        Assert.True(
            OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent(MiddlewareException));
        Assert.True(
            OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent(MiddlewareFinished));
        Assert.False(
            OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent("Other.Event"));
    }

    [Fact]
    public void Should_ignore_unknown_and_invalid_events()
    {
        // Arrange
        var observer = new OcelotDiagnosticListenerObserver(_listener);
        var diagnosticListener = new DiagnosticListener("OcelotTest");
        using var subscription = diagnosticListener.Subscribe(observer, OcelotDiagnosticListenerObserver.IsMiddlewareAnalysisEvent);

        // Act
        diagnosticListener.Write(MiddlewareStarting, new { name = "name" });
        diagnosticListener.Write(MiddlewareException, null);
        diagnosticListener.Write(MiddlewareFinished, new { name = 1, httpContext = _httpContext });
        observer.OnNext(new KeyValuePair<string, object>("Other.Event", new { name = "name" }));

        // Assert
        _logger.Verify(x => x.LogTrace(It.IsAny<Func<string>>()), Times.Never);
    }

    [Fact]
    public void Should_ignore_observer_lifecycle_notifications()
    {
        // Arrange
        var observer = new OcelotDiagnosticListenerObserver(_listener);

        // Act
        observer.OnError(new Exception("oh no"));
        observer.OnCompleted();

        // Assert
        _logger.Verify(x => x.LogTrace(It.IsAny<Func<string>>()), Times.Never);
    }

    [Fact]
    public void Should_reject_a_null_listener()
    {
        // Arrange, Act, Assert
        Assert.Throws<ArgumentNullException>(() => new OcelotDiagnosticListenerObserver(null));
    }
}
