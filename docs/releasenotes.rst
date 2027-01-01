.. role:: htm(raw)
    :format: html

.. _welcome:

#######
Welcome
#######
.. _25.0: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.0
.. _25.0.0: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.0
.. _25.0.1: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.1
.. _25.0.2: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.2
.. _25.0.3: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.3
.. _26.0.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
.. _10.0.401: https://dotnet.microsoft.com/en-us/download/dotnet/10.0
.. _10.0.402: https://dotnet.microsoft.com/en-us/download/dotnet/10.0
.. _10.0.404: https://dotnet.microsoft.com/en-us/download/dotnet/10.0
.. _2352: https://github.com/ThreeMammals/Ocelot/issues/2352
.. _2428: https://github.com/ThreeMammals/Ocelot/issues/2428
.. _1387: https://github.com/ThreeMammals/Ocelot/pull/1387
.. _@KeesV: https://github.com/KeesV

.. Welcome to the Ocelot `25.0`_ documentation!

.. warning::
  | Version `26.0 <https://github.com/ThreeMammals/Ocelot/milestone/12>`_ is in development! Full changelog: `main...develop <https://github.com/ThreeMammals/Ocelot/compare/main...develop>`_
  | Read the latest **25.0** documentation here: `v25.0 <https://ocelot.readthedocs.io/en/25.0/>`_

It is recommended to read all :ref:`release-notes` if you have deployed the Ocelot app in a production environment and are planning to upgrade to major, minor or patched versions.

.. The major version `25.0.0`_ includes several patches, the history of which is outlined below.

.. .. admonition:: Patches

..  - `25.0.1`_, on September 14, 2026: Reference SDK `10.0.401`_ (Runtime `10.0.12 <https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.12/10.0.12.md>`_)
..  - `25.0.2`_, on October 15, 2026: Reference SDK `10.0.402`_ (Runtime `10.0.13 <https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.13/10.0.13.md>`_).
..    Hotfix for bugs `2352`_ and `2428`_, a :doc:`../features/dynamic-routing` patch.
..  - `25.0.3`_, on November 17, 2026: Reference SDK `10.0.404`_ (Runtime `10.0.15 <https://github.com/dotnet/core/blob/main/release-notes/10.0/10.0.15/10.0.15.md>`_).
..    .NET 8/9 support has ended; the ``net8.0`` and ``net9.0`` target frameworks remain in this patch.

.. _release-notes:

📢 Release Notes
-----------------

  | Release Tag: `26.0.0`_ (to be created)
  | Release Codename: `.NET 11 <https://github.com/ThreeMammals/Ocelot/milestone/12>`_
  | Release Date: December 2026

To be added...

🆕 What's New?
----------------
.. _@Sacrilege: https://github.com/Sacrilege
.. _1521: https://github.com/ThreeMammals/Ocelot/pull/1521
.. _WebClient.UseDefaultCredentials: https://learn.microsoft.com/en-us/dotnet/api/system.net.webclient.usedefaultcredentials
.. _SocketsHttpHandler.Credentials: https://learn.microsoft.com/en-us/dotnet/api/system.net.http.socketshttphandler.credentials

* :ref:`HTTP Handler <config-http-handler-options>`: The *"Pass-through Credentials"* feature was added by `@Sacrilege`_ in pull request `1521`_.

  This feature is the result of updates to three Ocelot features: :doc:`../features/configuration`, :doc:`../features/authentication`, and :doc:`../features/authorization`.
  Note that the *HTTP Handler*, a :class:`SocketsHttpHandler` object, is created by :class:`MessageInvokerPool`.

  * :doc:`../features/configuration`: The :ref:`config-http-handler-options` schema was extended for downstream credential handling.

    The configuration model now exposes ``UseCredentials`` for route-level *HTTP handler* setup, allowing Ocelot to initialize ``SocketsHttpHandler.Credentials`` with the default network credentials used by the current execution context.
    This complements the :doc:`../features/authentication` and :doc:`../features/authorization` features by enabling Windows-authenticated downstream calls to be configured per route without changing the broader gateway behavior.

  * :doc:`../features/authentication`: The ":ref:`Pass Through Authentication <authentication-pass-through>`" feature.

    When :ref:`config-http-handler-options` ``UseCredentials`` is enabled for a route, Ocelot initializes ``SocketsHttpHandler.Credentials`` to use default credentials for the outbound HTTP request.
    This is especially useful for Windows Integrated Authentication scenarios, including NTLM and Kerberos, where the downstream service or proxy expects the caller's identity to be propagated without explicitly setting credentials in code.
    The setting is scoped to the route, which keeps authentication behavior predictable and avoids forcing a global credential policy across every downstream service.
    For .NET developers, this is the same general pattern described by `WebClient.UseDefaultCredentials`_, but applied at the Ocelot :ref:`HTTP Handler <config-http-handler-options>` level for downstream requests.

  * :doc:`../features/authorization`: Route-level credential configuration was aligned with authorization scenarios through the ":ref:`authorization-pass-through`" feature.

    Authorization rules remain claim-based and route-scoped, while ``UseCredentials`` controls how the downstream HTTP client authenticates to the target service.
    This allows Windows-authenticated routes to coexist with existing route policy checks and claim requirements without altering the authorization model itself.

.. _1389: https://github.com/ThreeMammals/Ocelot/pull/1389
.. _1741: https://github.com/ThreeMammals/Ocelot/discussions/1741
.. _@crb02005: https://github.com/crb02005

* :doc:`../features/aggregation`: The ":ref:`Upstream HTTP Methods <agg-upstream-http-methods>`" feature was added by `@crb02005`_ in pull request `1389`_.

  Aggregate routes can now accept HTTP methods other than ``GET`` and proxy/forward request bodies to downstream services.
  The ``UpstreamHttpMethod`` option is available per aggregate route and globally in ``GlobalConfiguration``, and the two lists are merged.
  The default method, used as a fallback when JSON configuration is absent, can also be customized in C# by overriding the ``DefaultHttpMethod`` property of :class:`AggregatesCreator`.

.. _2421: https://github.com/ThreeMammals/Ocelot/pull/2421
.. _RFC 7578: https://www.rfc-editor.org/info/rfc7578/
.. _Content-Type: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Content-Type

* :doc:`../features/request-proxying`: The ``multipart/form-data`` `Content-Type`_ header handling was improved by `@rodri-oliveira-dev`_ in pull request `2421`_.

  Ocelot now preserves multipart boundaries and file payloads when routing and multiplexing (aggregation) upload requests across downstream services,
  and the new documentation explains the supported scenarios and validation coverage for file uploads.
  This feature is especially useful for BFF scenarios where a single upstream request may need to be routed to multiple downstream services, each of which may require access to the same uploaded files or form data.
  Thorough testing was performed to ensure that Ocelot correctly handles multipart requests following `RFC 7578`_ specification.

.. _@mantasaudickas: https://github.com/mantasaudickas
.. _@raman-m: https://github.com/raman-m
.. _1198: https://github.com/ThreeMammals/Ocelot/pull/1198

* :doc:`../features/dynamic-routing`: Service discovery routing is now backed by the pluggable :class:`IDynamicRouting` and :class:`IUrlPathDynamicRouting` abstractions.
  A major upgrade of *dynamic routing* introduces a new ":ref:`Built-in Dynamic Routers <dr-built-in-routers>`" feature by `@mantasaudickas`_ (idea) and `@raman-m`_ (implementation) in pull request 1198_.
  And there is its own dedicated ":doc:`../features/dynamic-routing`" chapter in the documentation after extraction from the ":doc:`../features/servicediscovery`" chapter.

  The default ":ref:`dr-url-path-router`" extracts a service name from the first path segment and supports service namespaces.
  The new ":ref:`Multiple Segment URL Path Router <dr-multiple-segment-url-path-router>`" supports slash-containing service names in delimiter or segment-count mode, including opt-in request :ref:`dr-management-headers`,
  encoded delimiters, DI options, derived custom routers, and dynamic downstream path callbacks.
  Applications can replace the :ref:`dr-built-in-routers` through the ``AddDynamicRouting`` or ``AddOcelotDynamicRouting`` :doc:`dependency injection <../features/dependencyinjection>` helpers.

  The new :ref:`dr-dynamic-routing-schema` also allows the :ref:`global configuration <dr-global-configuration>` ``DynamicRouting`` JSON section to identify a router by either a simple type name from ``Ocelot.ServiceDiscovery`` or a C# fully qualified type name.
  ``UrlPath`` configures ``Delimiter``, ``Segments``, and ``Headers`` management.
  Invalid router names are rejected by the configuration validator during Ocelot startup, and the existing direct :class:`IConfiguration` :ref:`custom properties <config-custom-properties>` section remains the highest-priority option source.

  Configuration :ref:`dr-configuration-reloading-recipes` help to set up :class:`MultipleSegmentUrlPathDynamicRouter` to observe live :class:`FileGlobalConfiguration` :ref:`DynamicRouting options <dr-dynamic-routing-schema>`,
  so ``UrlPath`` values can be refreshed by a JSON provider with :ref:`config-reload-on-change` or by the :ref:`administration-api` without restarting Ocelot.
  Advanced applications can opt into the pilot :class:`DynamicRouterDispatcher` service to switch the concrete router at runtime; the default :class:`UrlPathDynamicRouter` registration and normal DI override behavior remain unchanged.

.. _1221: https://github.com/ThreeMammals/Ocelot/pull/1221
.. _@nurhat: https://github.com/nurhat

* :doc:`../features/caching`: New :ref:`Middleware Injection <caching-middleware-injection>` options were added by `@nurhat`_ in pull request 1221_.

  :class:`OutputCacheMiddleware` has been redeveloped as a subclass-friendly caching middleware.
  Applications can inject a complete delegate or a middleware type through :class:`OcelotPipelineConfiguration`,
  and derived middleware can override protected virtual methods for cache eligibility, restoration of cached responses, and creation of cache entries.
  This enables focused cache behavior customization without replacing the surrounding Ocelot pipeline.

.. _1405: https://github.com/ThreeMammals/Ocelot/pull/1405
.. _1408: https://github.com/ThreeMammals/Ocelot/issues/1408
.. _@EliSyrota: https://github.com/EliSyrota

* :doc:`../features/loadbalancer`: :ref:`Sticky-session <lb-cookiestickysessions-balancer>` storage is now replaceable and supports shared distributed caches,
  as proposed in issue 1408_ and implemented by `@EliSyrota`_ in pull request 1405_.

  :ref:`CookieStickySessions balancer <lb-cookiestickysessions-balancer>` now uses the asynchronous :class:`ILoadBalancerStickySessionStorage` abstraction instead of its private Pub-Sub expiry scheduler.
  The default :class:`MemoryCacheStickySessionStorage` uses :class:`IMemoryCache` and renews its absolute TTL on each request,
  while :class:`DistributedCacheStickySessionStorage` provides an :class:`IDistributedCache` implementation with a stable serialized payload.
  Custom implementations can be registered through ``AddStickySessionStorage<T>()`` and ``AddOcelotStickySessionStorage<T>()``,
  with long-name aliases available for both :class:`IOcelotBuilder` and :class:`IServiceCollection`.

* :doc:`../features/authentication`: The :ref:`WWW-Authenticate Header <authentication-www-authenticate>` feature was implemented by `@KeesV`_ in pull request `1387`_.

  Ocelot preserves origin challenge headers, emits gateway challenge headers for authentication failures,
  supports multiple authentication schemes, and provides route/global Bearer realm, error description,
  resource metadata, HTTPS requirement, and downstream credential-hiding options.
  Insufficient-scope authorization failures can return a Bearer challenge with the configured required scopes.

  The implementation involved cascading updates to the following Ocelot features:

  * :doc:`../features/configuration`: The :ref:`Authentication Options <authentication-options-schema>` now support
    ``BearerRealm``, ``BearerErrorDescription``, ``BearerResourceMetadata``, ``HideCredentials``, and ``RequireHttps``.

  * :doc:`../features/aggregation`: Auth challenge values are forwarded across multiplexed downstream contexts
    and preserved in the final aggregated upstream response.

  * :doc:`../features/request-proxying`: Request forwarding now always removes ``Proxy-Authorization``.
    When ``HideCredentials`` is enabled, ``Authorization`` is also removed before forwarding the downstream request.

  * :doc:`../features/responder`: :class:`IHttpResponder` gained ``SetAuthChallengeOnContext`` and :class:`HttpContextResponder` now writes challenge values to the upstream response.
    This is an interface-breaking change for custom implementations of :class:`IHttpResponder`.

🆙 What's Updated?
--------------------
.. _2193: https://github.com/ThreeMammals/Ocelot/issues/2193
.. _2201: https://github.com/ThreeMammals/Ocelot/pull/2201
.. _1188: https://github.com/ThreeMammals/Ocelot/issues/1188
.. _@rocleegithub: https://github.com/rocleegithub
.. _OData v4.02: https://docs.oasis-open.org/odata/odata/v4.02/odata-v4.02-part2-url-conventions.html
.. _2432: https://github.com/ThreeMammals/Ocelot/pull/2432
.. _2434: https://github.com/ThreeMammals/Ocelot/issues/2434
.. _2435: https://github.com/ThreeMammals/Ocelot/pull/2435
.. _@harikishan89: https://github.com/harikishan89
.. _Microsoft.Extensions.DiagnosticAdapter: https://www.nuget.org/packages/Microsoft.Extensions.DiagnosticAdapter/
.. _1337: https://github.com/ThreeMammals/Ocelot/pull/1337
.. _@iam-black: https://github.com/iam-black
.. _RequireClaim(claimType): https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authorization.authorizationpolicybuilder.requireclaim
.. _2462: https://github.com/ThreeMammals/Ocelot/pull/2462
.. _@MugundanMCW: https://github.com/MugundanMCW

* The major upgrade of :doc:`../features/dynamic-routing` under issue 1188_ (pull request 1198_) involved cascading updates to the following Ocelot features:

  * :doc:`../features/configuration`: The :ref:`config-global-configuration-schema` now includes ``DynamicRouting``, with nested ``Router`` and ``UrlPath`` options.
    Administration-based configuration replacement and :class:`IConfiguration` reloads now refresh the monitored global options on ":ref:`config-reload-on-change`".
    When a complete replacement is submitted through the :ref:`administration-api`, :ref:`custom properties <config-custom-properties>` omitted from the new document are not retained.

  * :doc:`../features/servicediscovery`: Added :class:`IDynamicRouting` abstraction for service-name, downstream-path, and service-state mapping, plus :class:`IUrlPathDynamicRouting` for URL-path-aware implementations.
    The :ref:`dr-built-in-routers` are :class:`UrlPathDynamicRouter` (the default first-segment router), :class:`MultipleSegmentUrlPathDynamicRouter` (delimiter/segment-count router), and the opt-in :class:`DynamicRouterDispatcher` for live router switching.

  * :doc:`../features/dependencyinjection`: Added :class:`IServiceCollection` extensions:
    ``AddOcelotDynamicRouting()``, ``AddOcelotDynamicRouting<T>()``,
    ``AddOcelotDynamicRouting<T>(Action{})``, and ``AddOcelotDynamicRouting<T>(bool)``.
    :class:`IOcelotBuilder` now exposes the matching ``AddDynamicRouting<T>()``, configured-options, and header-management overloads.

* :doc:`../features/headerstransformation`: A new ``{UpstreamScheme}`` :ref:`placeholder <ht-placeholders>` was added by `@rocleegithub`_ in pull request `2201`_.

  The ``{UpstreamScheme}`` :ref:`placeholder <ht-placeholders>` resolves the incoming request's scheme/protocol for route-level and global upstream header transformations, including :ref:`ht-x-forwarded-headers`.

* :doc:`../features/routing`: Thorough :ref:`OData Routing <routing-odata>` testing now covers `OData v4.02`_ resource paths and query options.
  This milestone was achieved and the ``UpstreamPathTemplate`` (bug 2143_) patch was merged by `@bekammo`_ in pull request 2430_.

  The test coverage includes literal `OData <https://learn.microsoft.com/en-us/odata/>`_ system paths, keys, type-qualified operations, nested query expressions, system query options, and parameter aliases.
  The updated :ref:`OData Routing <routing-odata>` documentation explains universal catch-all routes, endpoint-specific overrides, and transparent query-string forwarding.

* :doc:`../features/dependencyinjection`: New security registration helpers were added by `@nurhat`_ in pull request 1221_.

  :class:`IOcelotBuilder`'s ``AddSecurity<T>()`` and the :class:`IServiceCollection` ``AddOcelotSecurity<T>()``
  extension register custom :class:`ISecurityPolicy` implementations through dependency injection.
  Both helpers support replacing the default policy or registering an additional policy.
  Applications can therefore inject an independently implemented policy or a subclass of :class:`IPSecurityPolicy`
  while preserving access to constructor dependencies supplied by the host container.

* :doc:`../features/security`: :ref:`IP Security Policy <security-ip-policy>` was completely redeveloped by `@nurhat`_ in pull request 1221_
  for advanced, secure client-IP detection and customization.

  The default policy gives precedence to the transport-derived ``HttpContext.Connection.RemoteIpAddress``,
  does not trust forwarding or custom request headers by default, fails closed when configured IP rules cannot identify a client,
  and normalizes IPv6 loopback addresses.
  Custom subclasses can override protected virtual methods for the final address, detection strategy, ``X-Forwarded-For``,
  transport address, custom headers, and loopback normalization,
  allowing private-network and trusted-proxy deployments to provide an explicit client-address strategy.

  Acceptance coverage now verifies the public-internet security boundary from an attacker's perspective
  by enumerating spoofed ``X-Forwarded-For`` and ``REMOTE_ADDR`` values while confirming that the default policy still permits a legitimate transport IP.
  The :doc:`../features/security` feature also has its own dedicated documentation chapter,
  including best practices for public gateways, proxies, private networks, and custom IP policies.

* :doc:`../features/logging`: The deprecated `Microsoft.Extensions.DiagnosticAdapter`_ package dependency was removed by `@harikishan89`_ in pull request 2432_.

  Middleware Analysis events are now handled by a dedicated :class:`DiagnosticListener` observer,
  preserving the existing middleware-starting, exception, and middleware-finished logging and tracing behavior without the deprecated adapter and its transitive dependencies.

* :doc:`../features/authorization`: Empty ``RouteClaimsRequirement`` values now support ASP.NET Core `RequireClaim(claimType)`_ semantics in pull request 1337_ by `@iam-black`_.

  A ``null``, empty, or whitespace-only configured value requires the principal to contain at least one claim of the configured type while leaving that claim's value unrestricted.
  Ocelot now preserves such requirements during configuration binding and verifies claim presence before skipping value comparison,
  preventing an empty configured value from bypassing authorization.
  Unit and acceptance coverage now exercises type-only, static, dynamic, parser-error, and malformed-placeholder behavior,
  with the :ref:`Claims Authorization <claims-authorization>` section documenting the rules and their history.

* :doc:`../features/servicediscovery`: :doc:`../features/servicefabric` integration was moved into ``src/ServiceFabric/`` folder by `@raman-m`_ in pull request 2435_.

  The :doc:`../features/servicefabric` provider and path formatter remain part of Ocelot core, but service discovery configuration with ``"Type": "ServiceFabric"`` no longer enables the integration implicitly, and it now requires ``AddServiceFabric()`` after ``AddOcelot()``.
  Previously, routing support was partial for :doc:`../features/servicefabric` requests: conditional logic in :class:`DownstreamUrlCreatorMiddleware` could bypass normal routing behavior, especially :ref:`routing-query-placeholders`.
  This pull request refactors downstream URL formatting and adds acceptance coverage for :doc:`../features/servicefabric` routing.
  :ref:`routing-placeholders`, Query Placeholders, upstream-host/header routing, path/query transformations, catch-all routing, and the remaining routing scenarios are now expected to use the complete Ocelot :doc:`../features/routing` pipeline.
  This support should currently be considered pilot functionality.
  Users relying on :doc:`../features/servicefabric` routing should test their routes and report any missing or incorrect behavior so the Ocelot team can improve it.
  This begins the :doc:`../features/servicefabric` provider upgrade tracked by epic 2434_;
  applications that rely on :doc:`../features/servicefabric` should expect additional :ref:`breaking-changes` as that work continues.

* :doc:`../building/building`: ARM64 architecture support was validated by `@MugundanMCW`_ in pull request `2462`_.

  Ocelot CI builds and tests x64 and ARM64 variants on Windows, Linux, and macOS.
  ARM64 publish checks use ``win-arm64``, ``linux-arm64``, and ``osx-arm64`` runtime identifiers.
  The Ocelot NuGet package remains architecture-neutral, with managed assemblies for the supported .NET 10 and .NET 11 target frameworks.

📦 Patches Included
---------------------
.. _1687: https://github.com/ThreeMammals/Ocelot/issues/1687
.. _2420: https://github.com/ThreeMammals/Ocelot/pull/2420
.. _@rodri-oliveira-dev: https://github.com/rodri-oliveira-dev
.. _RFC 9110: https://www.rfc-editor.org/rfc/rfc9110#section-15.6.5
.. _2143: https://github.com/ThreeMammals/Ocelot/issues/2143
.. _2430: https://github.com/ThreeMammals/Ocelot/pull/2430
.. _@bekammo: https://github.com/bekammo

* :doc:`../features/errorcodes`: Issue `1687`_ was patched by `@rodri-oliveira-dev`_ in pull request `2420`_.

  Ocelot now returns ``504 Gateway Timeout`` when a downstream request times out, in accordance with `RFC 9110`_.
  Client-request cancellation behavior and existing QoS/circuit-breaker behavior remain unchanged.
  Related timeout tests and documentation were updated accordingly.

.. _679: https://github.com/ThreeMammals/Ocelot/issues/679
.. _2414: https://github.com/ThreeMammals/Ocelot/pull/2414
.. _@Ommmarr111: https://github.com/Ommmarr111

* :doc:`../features/authorization`: Issue `679`_ was patched by `@Ommmarr111`_ in pull request `2414`_.

  ``RouteClaimsRequirement`` authorization options now preserve URL-shaped claim type keys such as ``http://schemas.microsoft.com/ws/2008/06/identity/claims/role`` when loaded from configuration.
  ASP.NET Core's binder previously split keys on ``:`` and silently discarded the requirement, causing standard .NET claim types to stop matching routes.
  The fix reconstructs the original keys after binding so authorization policies continue to work correctly.

* :doc:`../features/routing`: Issue `2143`_ was patched by `@bekammo`_ in pull request 2430_.

  Ocelot now matches all non-placeholder text in ``UpstreamPathTemplate`` literally,
  so special characters in OData_ URLs—including ``$``, parentheses, and dots—are forwarded without regular-expression escaping or unintended matches.
  :ref:`routing-placeholders` remain dynamic, and existing path and query-string routing behavior is preserved.

🔒 Security Patches
--------------------
.. _2446: https://github.com/ThreeMammals/Ocelot/pull/2446
.. _@markofranjic: https://github.com/markofranjic
.. _GHSA-3jpf-4rxj-6xx5: https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5

* :doc:`../features/authentication` and :doc:`../features/authorization`: Security advisory `GHSA-3jpf-4rxj-6xx5`_ was patched by `@markofranjic`_ in pull request `2446`_.

  Ocelot now skips authentication and authorization for :ref:`OPTIONS requests <authentication-options-requests>` only when the request is forwarded downstream as ``OPTIONS``.
  If :doc:`../features/methodtransformation` sends the request with another ``DownstreamHttpMethod``, Ocelot authenticates and authorizes it like any other request.
  The patch is scheduled for the `26.0`_ release.

.. _breaking-changes:

⚠️ Breaking Changes
------------------------

1. Introduced in pull request 1198_:

* (IBC) :class:`IDownstreamRouteProvider` now requires ``Route Get(HttpRequest, out IEnumerable<Error>)``.
  The previous string-based overload remains but is obsolete; custom providers must implement the request-based method.
  Custom service-name extraction must now implement :class:`IDynamicRouting` (or :class:`IUrlPathDynamicRouting`) and be registered as :class:`IDynamicRouting`.
  Consequently, :class:`DiscoveryDownstreamRouteFinder` does not parse service names anymore, and the class has an :class:`IDynamicRouting` dependency now.

* ``GlobalConfiguration.DynamicRouting`` is now a reserved schema section.
  Existing configurations that used that property name for unrelated custom data may fail startup unless it contains a valid required ``Router`` value and supported option shape.

* (IBC) The public :class:`FileAndInternalConfigurationSetter` constructor now has optional :class:`IConfiguration` and :class:`IOptionsMonitorCache{FileGlobalConfiguration}` parameters.
  Source callers using three arguments continue to compile, but precompiled consumers must be rebuilt because the CLR constructor signature changed.

* Downstream path-manipulation public types moved from ``Ocelot.PathManipulation`` and ``Ocelot.DownstreamPathManipulation.Middleware`` into ``Ocelot.DownstreamPathManipulation``:
  :class:`IChangeDownstreamPathTemplate`, :class:`ChangeDownstreamPathTemplate`, and :class:`ClaimsToDownstreamPathMiddleware`.
  Update namespaces in downstream applications.

* (IBC) :class:`IOcelotBuilder` gained the three ``AddDynamicRouting<T>`` overloads.
  Applications with third-party :class:`IOcelotBuilder` implementations must implement the new members.

2. Introduced in pull request 1221_:

* (IBC) The implicit public parameterless :class:`IPSecurityPolicy` constructor was replaced by
  ``IPSecurityPolicy(IHttpContextAccessor)``.
  Existing direct construction and derived classes relying on an implicit ``base()`` constructor must provide the accessor.
  Existing binaries can also fail because the previous constructor is absent.

* (IBC) :class:`IOcelotBuilder` gained the ``AddSecurity<T>(bool forcedReplacement = true)`` member.
  Third-party implementations of :class:`IOcelotBuilder` must implement it.
  Invoking the new member on an older implementation can also fail at runtime.

* Configured IP security rules now fail closed when the client IP cannot be determined.
  Such requests return ``403 Forbidden`` instead of being allowed.
  Deployments must ensure that ``HttpContext.Connection.RemoteIpAddress`` is populated,
  configure trusted proxy middleware, or register a custom :class:`IPSecurityPolicy`.

* Public parameter names changed from ``downstreamRoute`` to ``route`` and, in caching middleware,
  from ``httpContext`` to ``context``.
  Calls using the former names as named arguments must be updated; positional and binary calls are unaffected.

* The cache key for a configured multi-value request header now uses CSV separators instead of concatenating values without separators.
  Shared or persistent caches can miss existing entries after upgrade, so flush affected cache regions when deploying.

3. Introduced in pull request 2432_:

* `Microsoft.Extensions.DiagnosticAdapter`_ is no longer a transitive Ocelot dependency.
  Applications that use it directly must reference the package explicitly.

4. Introduced in pull request 1405_:

* (IBC) The public :class:`CookieStickySessions` constructor now accepts :class:`LoadBalancerOptions`
  and :class:`ILoadBalancerStickySessionStorage` instead of the cookie name, expiry value, and ``IBus<StickySession>``.
  Applications constructing the load balancer directly must update their calls.

* (IBC) ``CookieStickySessions.Update(string, StickySession)`` was replaced by
  ``UpdateAsync(string, StickySession, CancellationToken)``.
  Derived classes that call the protected method must switch to the asynchronous version.

* (IBC) :class:`CookieStickySessionsCreator` no longer has an implicit parameterless constructor
  and now requires :class:`ILoadBalancerStickySessionStorage`.

* (IBC) :class:`IOcelotBuilder` gained ``AddLoadBalancerStickySessionStorage<T>()`` and ``AddStickySessionStorage<T>()``.
  Third-party :class:`IOcelotBuilder` implementations must implement the new members.

5. Introduced in pull request 2435_:

* Service Fabric service discovery is now opt-in.
  Applications using ``"Type": "ServiceFabric"`` must call ``AddServiceFabric()`` after ``AddOcelot()``;
  configuration alone no longer activates the provider or its path formatting.

* Service Fabric types moved to the ``Ocelot.ServiceFabric`` namespace.
  :class:`ServiceFabricServiceDiscoveryProvider` and :class:`ServiceFabricConfiguration` users must update their imports from the former service-discovery namespaces.

* (IBC) :class:`IServiceDiscoveryProvider` now requires a ``Name`` property, and provider-finder results are matched against that property
  instead of the provider implementation's class name.
  Custom providers must expose their configured type through ``Name``.

* (IBC) :meth:`IServiceDiscoveryProvider.GetAsync` now has the signature
  ``Task<IEnumerable<Service>> GetAsync(CancellationToken cancellationToken = default)``.
  Custom providers must return ``IEnumerable<Service>`` and accept the cancellation token;
  load balancers pass the HTTP request cancellation token to discovery.

* (IBC) :class:`IDownstreamPathFormatter` now also exposes ``Replace(string, IReadOnlyList<PlaceholderNameAndValue>)``.
  :class:`IDownstreamPathPlaceholderReplacer` and :class:`DownstreamPathPlaceholderReplacer` were removed.
  Custom implementations must merge placeholder replacement into their formatter and remove the old constructor dependency.

* (IBC) :class:`DownstreamUrlCreatorMiddleware` now receives only :class:`IDownstreamPathFormatter`
  for both placeholder replacement and downstream URL formatting.
  Direct construction and derived classes must supply the combined formatter;
  the default core registration uses :class:`DefaultDownstreamPathFormatter`.

* (IBC) :meth:`IDownstreamPathFormatter.Format` now always executes and returns ``void``;
  it replaces the optional Boolean ``TryFormat`` contract.
  :class:`DefaultDownstreamPathFormatter` owns standard placeholder and query-string processing,
  while feature-specific formatters extend that behavior.
  Service Fabric requests now support path/query placeholders, catch-all query strings, and query merging without bypassing default routing behavior.

* The :class:`IServiceDiscoveryProvider` and :class:`ConfigurationServiceProvider` namespaces were shortened from
  ``Ocelot.ServiceDiscovery.Providers`` to ``Ocelot.ServiceDiscovery``.
  Consumers must update their imports.

🧑‍💻 Contributing
------------------
.. _Pull requests: https://github.com/ThreeMammals/Ocelot/pulls
.. _issues: https://github.com/ThreeMammals/Ocelot/issues
.. _Ocelot GitHub: https://github.com/ThreeMammals/Ocelot/
.. _Ocelot Discussions: https://github.com/ThreeMammals/Ocelot/discussions
.. _Identity-verification procedure for first-time contributors: https://github.com/ThreeMammals/Ocelot/discussions/2441
.. _ideas: https://github.com/ThreeMammals/Ocelot/discussions/categories/ideas
.. _questions: https://github.com/ThreeMammals/Ocelot/discussions/categories/q-a
.. |octocat| image:: images/octocat.png
  :alt: octocat
  :height: 25
  :class: img-valign-middle
  :target: https://github.com/ThreeMammals/Ocelot/

`Pull requests`_, `issues`_, and commentary are welcome at the `Ocelot GitHub`_ repository.
For `ideas`_ and `questions`_, please post them in the `Ocelot Discussions`_ space. |octocat|

Our :doc:`../building/devprocess` is a part of successful :doc:`../building/releaseprocess`.
If you are a new contributor, it is crucial to read :doc:`../building/devprocess` attentively to grasp our methods for efficient and swift feature delivery.
We, as a team, advocate adhering to :ref:`dev-best-practices` throughout the development phase.

.. important::
  Maintainers may ask first-time contributors to complete identity verification based on a public `LinkedIn <https://www.linkedin.com/>`_ profile linked to their GitHub profile;
  **Ocelot does not accept pull requests from automated AI agents.**
  See the `Identity-verification procedure for first-time contributors`_ for details.

We extend our best wishes for your successful contributions to the Ocelot product! |octocat|
