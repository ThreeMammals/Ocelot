using Microsoft.AspNetCore.Http;
using System.Linq.Expressions;
using System.Reflection;

namespace Ocelot.Logging;

using PropertyGetter = Func<object, object>;
using PropertyGetterKey = (Type PayloadType, string PropertyName);

public sealed class OcelotDiagnosticListenerObserver : IObserver<KeyValuePair<string, object>>
{
    public const string MiddlewareStarting = "Microsoft.AspNetCore.MiddlewareAnalysis.MiddlewareStarting";
    public const string MiddlewareException = "Microsoft.AspNetCore.MiddlewareAnalysis.MiddlewareException";
    public const string MiddlewareFinished = "Microsoft.AspNetCore.MiddlewareAnalysis.MiddlewareFinished";

    private static readonly ConcurrentDictionary<PropertyGetterKey, PropertyGetter> PropertyGetters = new();

    private readonly OcelotDiagnosticListener _listener;

    public OcelotDiagnosticListenerObserver(OcelotDiagnosticListener listener)
    {
        ArgumentNullException.ThrowIfNull(listener);
        _listener = listener;
    }

    public static bool IsMiddlewareAnalysisEvent(string eventName)
        => eventName is MiddlewareStarting or MiddlewareException or MiddlewareFinished;

    public void OnNext(KeyValuePair<string, object> diagnosticEvent)
    {
        var payload = diagnosticEvent.Value;
        switch (diagnosticEvent.Key)
        {
            case MiddlewareStarting
                when TryGetValue(payload, "httpContext", out HttpContext context) && TryGetValue(payload, "name", out string name):
                _listener.OnMiddlewareStarting(context, name);
                break;
            case MiddlewareException
                when TryGetValue(payload, "exception", out Exception exception) && TryGetValue(payload, "name", out string name):
                _listener.OnMiddlewareException(exception, name);
                break;
            case MiddlewareFinished
                when TryGetValue(payload, "httpContext", out HttpContext context) && TryGetValue(payload, "name", out string name):
                _listener.OnMiddlewareFinished(context, name);
                break;
        }
    }

    public void OnError(Exception error)
    {
        // Diagnostic failures must not affect request processing.
        // DiagnosticListener never calls OnError. -> https://github.com/ThreeMammals/Ocelot/pull/2432#discussion_r4863318052
    }

    public void OnCompleted()
    {
        // The application-lifetime subscription has no completion work.
    }

    private static bool TryGetValue<T>(object payload, string propertyName, out T value)
    {
        value = default;
        if (payload is null)
            return false;

        var getter = PropertyGetters
            .GetOrAdd(key: (payload.GetType(), propertyName), // To use tuple or not to use? That's the question. -> manual hash code as a key?
                      valueFactory: CreateGetter);
        if (getter(payload) is T typedValue)
        {
            value = typedValue;
            return true;
        }

        return false;
    }

    // ASP.NET Core publishes MiddlewareAnalysis payloads as anonymous types, so they cannot be cast at compile time.
    private static PropertyGetter CreateGetter(PropertyGetterKey key)
    {
        var property = key.PayloadType.GetProperty(key.PropertyName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.IgnoreCase);
        if (property is null)
            return None;

        var payload = Expression.Parameter(typeof(object), "payload");
        var typedPayload = Expression.Convert(payload, key.PayloadType);
        var propertyValue = Expression.Property(typedPayload, property);
        var boxedValue = Expression.Convert(propertyValue, typeof(object));
        return Expression.Lambda<PropertyGetter>(boxedValue, payload).Compile();
    }

    private static object None(object payload) => null;
}
