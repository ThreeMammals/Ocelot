<!--
{{0}} -> {0}
{{1}} -> {1}
Tag to substitute: {0}
https://www.nuget.org/packages/Ocelot/{0}
-->

## Autumn 2026 (version 26.0) a.k.a. ".NET 11" release
> **Milestone: [Autumn'26](https://github.com/ThreeMammals/Ocelot/milestone/12)**
> Codenamed: **[.NET 11](https://github.com/ThreeMammals/Ocelot/milestone/12)**
> Read the Docs: [Ocelot 26.0](https://ocelot.readthedocs.io/en/26.0/) with [PDF](https://ocelot.readthedocs.io/_/downloads/en/26.0/pdf/)

### :information_source: About

> [!WARNING]
> Version [26.0](https://github.com/ThreeMammals/Ocelot/milestone/12) is in development!
> Full changelog: [main...develop](https://github.com/ThreeMammals/Ocelot/compare/main...develop)
> Read the latest **25.0** documentation here: [v25.0](https://ocelot.readthedocs.io/en/25.0/)

### :new: What's New?

* [HTTP Handler](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#httphandleroptions): The *"Pass-through Credentials"* feature was added by @Sacrilege in pull request #1521.

  This feature is the result of updates to three Ocelot features: [Configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst), [Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst), and [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst). Note that the *HTTP Handler*, a `SocketsHttpHandler` object, is created by `MessageInvokerPool`.

  * [Configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst): The [HTTP Handler options](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#httphandleroptions) schema was extended for downstream credential handling.

    The configuration model now exposes `UseCredentials` for route-level *HTTP handler* setup, allowing Ocelot to initialize `SocketsHttpHandler.Credentials` with the default network credentials used by the current execution context. This complements the [Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst) and [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst) features by enabling Windows-authenticated downstream calls to be configured per route without changing the broader gateway behavior.

  * [Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst): The "[Pass Through Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst#pass-through-authentication-6)" feature.

    When [HTTP Handler options](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#httphandleroptions) `UseCredentials` is enabled for a route, Ocelot initializes `SocketsHttpHandler.Credentials` to use default credentials for the outbound HTTP request. This is especially useful for Windows Integrated Authentication scenarios, including NTLM and Kerberos, where the downstream service or proxy expects the caller's identity to be propagated without explicitly setting credentials in code. The setting is scoped to the route, which keeps authentication behavior predictable and avoids forcing a global credential policy across every downstream service. For .NET developers, this is the same general pattern described by [WebClient.UseDefaultCredentials](https://learn.microsoft.com/en-us/dotnet/api/system.net.webclient.usedefaultcredentials), but applied at the Ocelot [HTTP Handler](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#httphandleroptions) level for downstream requests.

  * [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst): Route-level credential configuration was aligned with authorization scenarios through the "[Pass Through Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst#pass-through-authorization-1)" feature.

    Authorization rules remain claim-based and route-scoped, while `UseCredentials` controls how the downstream HTTP client authenticates to the target service. This allows Windows-authenticated routes to coexist with existing route policy checks and claim requirements without altering the authorization model itself.

* [Aggregation](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/aggregation.rst): The "[Upstream HTTP Methods](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/aggregation.rst#upstream-http-methods-4)" feature was added by @crb02005 in pull request #1389.

  Aggregate routes can now accept HTTP methods other than `GET` and proxy/forward request bodies to downstream services. The `UpstreamHttpMethod` option is available per aggregate route and globally in `GlobalConfiguration`, and the two lists are merged. The default method, used as a fallback when JSON configuration is absent, can also be customized in C# by overriding the `DefaultHttpMethod` property of `AggregatesCreator`.

[RFC 7578]: https://www.rfc-editor.org/info/rfc7578/
[Content-Type]: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Content-Type

* [Request Proxying](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/request-proxying.rst): The `multipart/form-data` [Content-Type] header handling was improved by @rodri-oliveira-dev in pull request #2421.

  Ocelot now preserves multipart boundaries and file payloads when routing and multiplexing (aggregation) upload requests across downstream services, and the new documentation explains the supported scenarios and validation coverage for file uploads. This feature is especially useful for BFF scenarios where a single upstream request may need to be routed to multiple downstream services, each of which may require access to the same uploaded files or form data. Thorough testing was performed to ensure that Ocelot correctly handles multipart requests following [RFC 7578] specification.

* [Dynamic Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst): Service discovery routing is now backed by the pluggable `IDynamicRouting` and `IUrlPathDynamicRouting` abstractions. A major upgrade of *dynamic routing* under issue #1188 (pull request #1198) introduces a new "Built-in Dynamic Routers" feature by @mantasaudickas (idea) and @raman-m (implementation). It also has a dedicated [Dynamic Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst) chapter after extraction from the [Service Discovery](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicediscovery.rst) chapter.

  The default "[URL-Path Router](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#url-path-router)" extracts a service name from the first path segment and supports service namespaces. The new "[Multiple Segment URL-Path Router](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#multiple-segment-url-path-router)" supports slash-containing service names in delimiter or segment-count mode, including opt-in request [management headers](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#management-headers), encoded delimiters, DI options, derived custom routers, and dynamic downstream path callbacks. Applications can replace the [built-in dynamic routers](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#built-in-routers) through the `AddDynamicRouting` or `AddOcelotDynamicRouting` [dependency injection](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dependencyinjection.rst) helpers.

  The new [DynamicRouting Options Schema](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#dynamicrouting-options-schema) also allows [global configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#global-configuration) `DynamicRouting` JSON section to identify a router by either a simple type name from `Ocelot.ServiceDiscovery` or a C# fully qualified type name. `UrlPath` configures `Delimiter`, `Segments`, and header management. Invalid router names are rejected by the configuration validator during Ocelot startup, and the existing direct `IConfiguration` [custom properties](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#extend-with-custom-properties) section remains the highest-priority option source.

  Configuration [Reloading recipes](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#reloading-recipes) help set up `MultipleSegmentUrlPathDynamicRouter` to observe live `FileGlobalConfiguration` [dynamic routing options](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#dynamicrouting-options-schema), so `UrlPath` values can be refreshed by a JSON provider with [Reload On Change](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#reload-on-change) or by the [Administration API](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/administration.rst#administration-api) without restarting Ocelot. Advanced applications can opt into the pilot `DynamicRouterDispatcher` service to switch the concrete router at runtime; the default `UrlPathDynamicRouter` registration and normal DI override behavior remain unchanged.

* [Caching](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/caching.rst): New [Middleware Injection](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/caching.rst#middleware-injection-4) options were added by @nurhat in pull request #1221.

  `OutputCacheMiddleware` has been redeveloped as a subclass-friendly caching middleware. Applications can inject a complete delegate or a middleware type through `OcelotPipelineConfiguration`, and derived middleware can override protected virtual methods for cache eligibility, restoration of cached responses, and creation of cache entries. This enables focused cache behavior customization without replacing the surrounding Ocelot pipeline.

* [Load Balancing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/loadbalancer.rst): [Sticky-session](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/loadbalancer.rst#cookiestickysessions-balancer) storage is now replaceable and supports shared distributed caches, as proposed in issue #1408 and implemented by @EliSyrota in pull request #1405.

  [CookieStickySessions](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/loadbalancer.rst#cookiestickysessions-balancer) load balancer now uses the asynchronous `ILoadBalancerStickySessionStorage` abstraction instead of its private Pub-Sub expiry scheduler. The default `MemoryCacheStickySessionStorage` uses `IMemoryCache` and renews its absolute TTL on each request, while `DistributedCacheStickySessionStorage` provides an `IDistributedCache` implementation with a stable serialized payload. Custom implementations can be registered through `AddStickySessionStorage<T>()` and `AddOcelotStickySessionStorage<T>()`, with long-name aliases available for both `IOcelotBuilder` and `IServiceCollection`.

* [Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst): The [WWW-Authenticate Header](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst#www-authenticate-header) feature was implemented by @KeesV in pull request #1387.

  Ocelot preserves origin challenge headers, emits gateway challenge headers for authentication failures, supports multiple authentication schemes, and provides route/global Bearer realm, error description, resource metadata, HTTPS requirement, and downstream credential-hiding options. Insufficient-scope authorization failures can return a Bearer challenge with the configured required scopes.

  The implementation involved cascading updates to the following Ocelot features:

  * [Configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst): The [Authentication Options](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst#authenticationoptions-schema) now support `BearerRealm`, `BearerErrorDescription`, `BearerResourceMetadata`, `HideCredentials`, and `RequireHttps`.
  * [Aggregation](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/aggregation.rst): Auth challenge values are forwarded across multiplexed downstream contexts and preserved in the final aggregated upstream response.
  * [Request Proxying](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/request-proxying.rst): Request forwarding now always removes `Proxy-Authorization`. When `HideCredentials` is enabled, `Authorization` is also removed before forwarding the downstream request.
  * [Responder](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/responder.rst): `IHttpResponder` gained `SetAuthChallengeOnContext`, and `HttpContextResponder` now writes challenge values to the upstream response. This is an interface-breaking change for custom responder implementations.

### :up: What's Updated?

* [Configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst), [Aggregation](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/aggregation.rst), [Request Proxying](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/request-proxying.rst), and [Responder](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/responder.rst) support pull request #1387's authentication-challenge changes.

  Authentication challenge handling now cascades through route/global configuration, multiplexed aggregation, downstream request credential filtering, and upstream response writing.

* The major upgrade of *dynamic routing* under issue #1188 (pull request #1198) involved cascading updates to the following Ocelot features:

  * [Configuration](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst): The [global configuration schema](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#global-configuration-schema) now includes `DynamicRouting`, with nested `Router` and `UrlPath` options. Administration-based configuration replacement and `IConfiguration` reloads now refresh the monitored global options in [configuration reloading](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#reload-on-change). When a complete replacement is submitted through the [Administration API](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/administration.rst#administration-api), [custom properties](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/configuration.rst#extend-with-custom-properties) omitted from the new document are not retained.

  * [Service Discovery](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicediscovery.rst): Added `IDynamicRouting` abstraction for service-name, downstream-path, and service-state mapping, plus `IUrlPathDynamicRouting` for URL-path-aware implementations. The [built-in dynamic routers](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dynamic-routing.rst#dr-built-in-routers) are `UrlPathDynamicRouter` (the default first-segment router), `MultipleSegmentUrlPathDynamicRouter` (delimiter/segment-count router), and the opt-in `DynamicRouterDispatcher` for live router switching.

  * [Dependency Injection](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dependencyinjection.rst): Added `IServiceCollection` extensions: `AddOcelotDynamicRouting()`, `AddOcelotDynamicRouting<T>()`, `AddOcelotDynamicRouting<T>(Action{})`, and `AddOcelotDynamicRouting<T>(bool)`.
    `IOcelotBuilder` now exposes the matching `AddDynamicRouting<T>()`, configured-options, and header-management overloads.

* [Headers Transformation](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/headerstransformation.rst): A new `{UpstreamScheme}` placeholder was added by @rocleegithub in pull request #2201.

  The `{UpstreamScheme}` [placeholder](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/headerstransformation.rst#placeholders) resolves the incoming request's scheme/protocol for route-level and global upstream header transformations, including [X-Forwarded-* headers](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/headerstransformation.rst#x-forwarded-headers).

* [Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst): Thorough [OData Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#odata-routing-9) testing now covers [OData v4.02](https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html) resource paths and query options. This milestone was achieved and the `UpstreamPathTemplate` (bug #2143) patch was merged by @bekammo in pull request #2430.

  The test coverage includes literal [OData](https://learn.microsoft.com/en-us/odata/) system paths, keys, type-qualified operations, nested query expressions, system query options, and parameter aliases. The updated [OData Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#odata-routing-9) documentation explains universal catch-all routes, endpoint-specific overrides, and transparent query-string forwarding.

* [Dependency Injection](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/dependencyinjection.rst): New security registration helpers were added by @nurhat in pull request #1221.

  `IOcelotBuilder.AddSecurity<T>()` and the `IServiceCollection.AddOcelotSecurity<T>()` extension register custom `ISecurityPolicy` implementations through dependency injection. Both helpers support replacing the default policy or registering an additional policy. Applications can therefore inject an independently implemented policy or a subclass of `IPSecurityPolicy` while preserving access to constructor dependencies supplied by the host container.

* [Security](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/security.rst): [IP Security Policy](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/security.rst#security-ip-policy) was completely redeveloped by @nurhat in pull request #1221 for advanced, secure client-IP detection and customization.

  The default policy gives precedence to the transport-derived `HttpContext.Connection.RemoteIpAddress`, does not trust forwarding or custom request headers by default, fails closed when configured IP rules cannot identify a client, and normalizes IPv6 loopback addresses. Custom subclasses can override protected virtual methods for the final address, detection strategy, `X-Forwarded-For`, transport address, custom headers, and loopback normalization, allowing private-network and trusted-proxy deployments to provide an explicit client-address strategy.

  Acceptance coverage now verifies the public-internet security boundary from an attacker's perspective by enumerating spoofed `X-Forwarded-For` and `REMOTE_ADDR` values while confirming that the default policy still permits a legitimate transport IP. The [Security](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/security.rst) feature also has its own dedicated documentation chapter, including best practices for public gateways, proxies, private networks, and custom IP policies.

* [Logging](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/logging.rst): The deprecated [Microsoft.Extensions.DiagnosticAdapter](https://www.nuget.org/packages/Microsoft.Extensions.DiagnosticAdapter) package dependency was removed by @harikishan89 in pull request #2432.

  Middleware Analysis events are now handled by a dedicated `DiagnosticListener` observer, preserving the existing middleware-starting, exception, and middleware-finished logging and tracing behavior without the deprecated adapter and its transitive dependencies.

* [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst): Empty `RouteClaimsRequirement` values now support ASP.NET Core `RequireClaim(claimType)` semantics in pull request #1337 by @iam-black.

  A `null`, empty, or whitespace-only configured value requires the principal to contain at least one claim of the configured type while leaving that claim's value unrestricted. Ocelot now preserves such requirements during configuration binding and verifies claim presence before skipping value comparison, preventing an empty configured value from bypassing authorization. Unit and acceptance coverage now exercises type-only, static, dynamic, parser-error, and malformed-placeholder behavior, with a dedicated [Claims Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst#claims-authorization-1) section documenting the rules and their history.

* [Service Discovery](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicediscovery.rst): [Service Fabric](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicefabric.rst) integration was moved into `src/ServiceFabric/` folder by @raman-m in pull request #2435.

  The [Service Fabric](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicefabric.rst) provider and path formatter remain part of Ocelot core, but service discovery configuration with `"Type": "ServiceFabric"` no longer enables the integration implicitly, and it now requires `AddServiceFabric()` after `AddOcelot()`.

  Previously, [routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst) support was partial for *Service Fabric* requests: conditional logic in `DownstreamUrlCreatorMiddleware` could bypass normal routing behavior, especially [Query Placeholders](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#routing-query-placeholders). This pull request refactors downstream URL formatting and adds acceptance coverage for *Service Fabric* routing. [Placeholders](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#routing-placeholders), [Query Placeholders](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#routing-query-placeholders), upstream-host/header routing, path/query transformations, catch-all routing, and the remaining routing scenarios are now expected to use the complete Ocelot [Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst) pipeline. This support should currently be considered pilot functionality. Users relying on *Service Fabric* routing should test their routes and report any missing or incorrect behavior so the Ocelot team can improve it. This begins the [Service Fabric](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/servicefabric.rst) provider upgrade tracked by epic #2434; applications that rely on *Service Fabric* should expect additional **breaking changes** as that work continues.

* [Build and CI](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/building/building.rst): ARM64 architecture support is now validated by @MugundanMCW in pull request #2462.

  Ocelot CI builds and tests x64 and ARM64 variants on Windows, Linux, and macOS. ARM64 publish checks use `win-arm64`, `linux-arm64`, and `osx-arm64` runtime identifiers. The published Ocelot package remains architecture-neutral, with managed assemblies for the supported .NET 10 and .NET 11 target frameworks.

### :package: Patches

[RFC 9110]: https://www.rfc-editor.org/rfc/rfc9110#section-15.6.5

* [Error Codes](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/errorcodes.rst): Issue #1687 was patched by @rodri-oliveira-dev in pull request #2420.

  Ocelot now returns `504 Gateway Timeout` when a downstream request times out, in accordance with [RFC 9110]. Client-request cancellation behavior and existing QoS/circuit-breaker behavior remain unchanged. Related timeout tests and documentation were updated accordingly.

* [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst): Issue #679 was patched by @Ommmarr111 in pull request #2414.

  `RouteClaimsRequirement` authorization options now preserve URL-shaped claim type keys such as `http://schemas.microsoft.com/ws/2008/06/identity/claims/role` when loaded from configuration. ASP.NET Core's binder previously split keys on `:` and silently discarded the requirement, causing standard .NET claim types to stop matching routes. The fix reconstructs the original keys after binding so authorization policies continue to work correctly.

* [Routing](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst): Issue #2143 was patched by @bekammo in pull request #2430.

  Ocelot now matches all non-placeholder text in `UpstreamPathTemplate` literally, so special characters in [OData](https://learn.microsoft.com/en-us/odata/) URLs—including `$`, parentheses, and dots—are forwarded without regular-expression escaping or unintended matches. [Placeholders](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/routing.rst#placeholders) remain dynamic, and existing path and query-string routing behavior is preserved.

### :lock: Security Patches

* [Authentication](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst) and [Authorization](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authorization.rst): Security advisory [GHSA-3jpf-4rxj-6xx5](https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5) was patched by @markofranjic in pull request #2446.

  Ocelot now skips authentication and authorization for [OPTIONS requests](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/authentication.rst#options-requests) only when the request is forwarded downstream as `OPTIONS`. If [Method Transformation](https://github.com/ThreeMammals/Ocelot/blob/develop/docs/features/methodtransformation.rst) sends the request with another `DownstreamHttpMethod`, Ocelot authenticates and authorizes it like any other request. The patch is scheduled for version 26.0 release.

### :warning: Breaking Changes

1. Introduced in pull request #1198:

* (IBC) `IDownstreamRouteProvider` now requires `Route Get(HttpRequest, out IEnumerable<Error>)`. The previous string-based overload remains but is obsolete; custom providers must implement the request-based method. Custom service-name extraction must now implement `IDynamicRouting` (or `IUrlPathDynamicRouting`) and be registered as `IDynamicRouting`. Consequently, `DiscoveryDownstreamRouteFinder` does not parse service names anymore, and the class has an `IDynamicRouting` dependency now.

* `GlobalConfiguration.DynamicRouting` is now a reserved schema section. Existing configurations that used that property name for unrelated custom data may fail startup unless it contains a valid required `Router` value and supported option shape.

* (IBC) The public `FileAndInternalConfigurationSetter` constructor now has optional `IConfiguration` and `IOptionsMonitorCache<FileGlobalConfiguration>` parameters. Source callers using three arguments continue to compile, but precompiled consumers must be rebuilt because the CLR constructor signature changed.

* Downstream path-manipulation public types moved from `Ocelot.PathManipulation` and `Ocelot.DownstreamPathManipulation.Middleware` into `Ocelot.DownstreamPathManipulation`: `IChangeDownstreamPathTemplate`, `ChangeDownstreamPathTemplate`, and `ClaimsToDownstreamPathMiddleware`.
  Update namespaces in downstream applications.

* (IBC) `IOcelotBuilder` gained the three `AddDynamicRouting<T>` overloads. Applications with third-party `IOcelotBuilder` implementations must implement the new members.

2. Introduced in pull request #1221:

* (IBC) The implicit public parameterless `IPSecurityPolicy` constructor was replaced by `IPSecurityPolicy(IHttpContextAccessor)`. Existing direct construction and derived classes relying on an implicit `base()` constructor must provide the accessor. Existing binaries can also fail because the previous constructor is absent.

* (IBC) `IOcelotBuilder` gained the `AddSecurity<T>(bool forcedReplacement = true)` member. Third-party implementations of `IOcelotBuilder` must implement it. Invoking the new member on an older implementation can also fail at runtime.

* Configured IP security rules now fail closed when the client IP cannot be determined. Such requests return `403 Forbidden` instead of being allowed. Deployments must ensure that `HttpContext.Connection.RemoteIpAddress` is populated, configure trusted proxy middleware, or register a custom `IPSecurityPolicy`.

* Public parameter names changed from `downstreamRoute` to `route` and, in caching middleware, from `httpContext` to `context`. Calls using the former names as named arguments must be updated; positional and binary calls are unaffected.

* The cache key for a configured multi-value request header now uses CSV separators instead of concatenating values without separators. Shared or persistent caches can miss existing entries after upgrade, so flush affected cache regions when deploying.

3. Introduced in pull request #2432:

* [Microsoft.Extensions.DiagnosticAdapter](https://www.nuget.org/packages/Microsoft.Extensions.DiagnosticAdapter/) is no longer a transitive Ocelot dependency. Applications that use it directly must reference the package explicitly.

4. Introduced in pull request #1405:

* (IBC) The public `CookieStickySessions` constructor now accepts `LoadBalancerOptions` and `ILoadBalancerStickySessionStorage` instead of the cookie name, expiry value, and `IBus<StickySession>`. Applications constructing the load balancer directly must update their calls.

* (IBC) `CookieStickySessions.Update(string, StickySession)` was replaced by `UpdateAsync(string, StickySession, CancellationToken)`. Derived classes that call the protected method must switch to the asynchronous version.

* (IBC) `CookieStickySessionsCreator` no longer has an implicit parameterless constructor and now requires `ILoadBalancerStickySessionStorage`.

* (IBC) `IOcelotBuilder` gained `AddLoadBalancerStickySessionStorage<T>()` and `AddStickySessionStorage<T>()`. Third-party `IOcelotBuilder` implementations must implement the new members.

5. Introduced in pull request #2435:

* Service Fabric service discovery is now opt-in. Applications using `"Type": "ServiceFabric"` must call `AddServiceFabric()` after `AddOcelot()`; configuration alone no longer activates the provider or its path formatting.

* Service Fabric types moved to the `Ocelot.ServiceFabric` namespace. `ServiceFabricServiceDiscoveryProvider` and `ServiceFabricConfiguration` users must update their imports from the former service-discovery namespaces.

* (IBC) `IServiceDiscoveryProvider` now requires a `Name` property, and provider-finder results are matched against that property instead of the provider implementation's class name. Custom providers must expose their configured type through `Name`.

* (IBC) `IServiceDiscoveryProvider.GetAsync()` now has the signature `Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)`. Custom providers must update their implementation to return `IEnumerable<Service>` and accept the cancellation token; load balancers now pass the HTTP request cancellation token to discovery.

* (IBC) `IDownstreamPathFormatter` now also exposes `Replace(string, IReadOnlyList<PlaceholderNameAndValue>)`. `IDownstreamPathPlaceholderReplacer` and `DownstreamPathPlaceholderReplacer` were removed; custom implementations must merge placeholder replacement into their formatter and remove the old constructor dependency.

* (IBC) `DownstreamUrlCreatorMiddleware` now receives only `IDownstreamPathFormatter` for both placeholder replacement and downstream URL formatting. Direct construction and derived classes must supply the combined formatter; the default core registration uses `DefaultDownstreamPathFormatter`.

* (IBC) `IDownstreamPathFormatter.Format(...)` now always executes and returns `void`; it replaces the optional Boolean `TryFormat(...)` contract. `DefaultDownstreamPathFormatter` owns standard placeholder and query-string processing, while feature-specific formatters extend that behavior. Service Fabric requests now support path/query placeholders, catch-all query strings, and query merging without bypassing default routing behavior.

* The `IServiceDiscoveryProvider` and `ConfigurationServiceProvider` namespaces were shortened from `Ocelot.ServiceDiscovery.Providers` to `Ocelot.ServiceDiscovery`. Consumers must update their imports.
