Security
========
.. contents:: Table of Contents
   :depth: 2
   :local:

.. _security-options:
.. _routing-security-options:

About [#f1]_
------------
  Class: :class:`SecurityMiddleware`

Ocelot provides IP allow-list and block-list filtering through the *Security* middleware (a.k.a. :class:`SecurityMiddleware` class).
The lists are configured with the ``SecurityOptions`` section and evaluated by the default :ref:`IPSecurityPolicy <security-ip-policy>`.

Ocelot uses the `IPAddressRange <https://github.com/jsakamoto/ipaddressrange>`_ package, licensed under the `MPL-2.0 license <https://github.com/jsakamoto/ipaddressrange/blob/master/LICENSE>`_, to expand IP patterns during configuration loading.
The supported patterns are:

.. list-table::
  :widths: 35 65
  :header-rows: 1

  * - *IP Rule*
    - *Example*
  * - Single IP
    - ``192.168.1.1``
  * - IP Range
    - ``192.168.1.1-192.168.1.250``
  * - IP Short Range
    - ``192.168.1.1-250``
  * - IP Subnet
    - ``192.168.1.0/255.255.255.0``
  * - CIDR IPv4
    - ``192.168.1.0/24``
  * - CIDR IPv6
    - ``fe80::/10``

.. _security-options-schema:

``SecurityOptions`` Schema
--------------------------

  Class: :class:`FileSecurityOptions`

The ``SecurityOptions`` schema has three properties:

.. code-block:: json

  "SecurityOptions": {
    "IPAllowedList": [],
    "IPBlockedList": [],
    "ExcludeAllowedFromBlocked": false
  }

.. list-table::
  :widths: 30 20 50
  :header-rows: 1

  * - *Property*
    - *Default*
    - *Description*
  * - ``IPAllowedList``
    - ``[]``
    - IP patterns allowed to access the route. When non-empty, a client IP not in the list is denied.
  * - ``IPBlockedList``
    - ``[]``
    - IP patterns denied access to the route. A blocked match is evaluated before the allow-list.
  * - ``ExcludeAllowedFromBlocked``
    - ``false``
    - Removes all expanded allowed addresses from the expanded blocked addresses.

.. _security-configuration:

Configuration
-------------

Here is a route-level example:

.. code-block:: json

  {
    "Routes": [
      {
        "UpstreamPathTemplate": "/products/{everything}",
        "DownstreamPathTemplate": "/{everything}",
        "DownstreamScheme": "https",
        "DownstreamHostAndPorts": [
          {
            "Host": "products.internal",
            "Port": 443
          }
        ],
        "SecurityOptions": {
          "IPBlockedList": [ "192.168.0.0/23" ],
          "IPAllowedList": [ "192.168.0.15", "192.168.1.15" ],
          "ExcludeAllowedFromBlocked": true
        }
      }
    ]
  }

This example blocks the whole ``192.168.0.0/23`` network except the two explicitly allowed addresses.
Patterns are parsed and expanded while Ocelot creates its internal configuration.
An invalid pattern produces no addresses.

``SecurityOptions`` can also be configured in ``GlobalConfiguration``:

.. code-block:: json

  {
    "Routes": [
      {
        "UpstreamPathTemplate": "/orders/{everything}",
        "DownstreamPathTemplate": "/{everything}",
        "DownstreamScheme": "https",
        "DownstreamHostAndPorts": [
          {
            "Host": "orders.internal",
            "Port": 443
          }
        ],
        "SecurityOptions": {}
      }
    ],
    "GlobalConfiguration": {
      "SecurityOptions": {
        "IPAllowedList": [ "10.0.0.0/8" ]
      }
    }
  }

The global options are used when both route-level lists are empty.
A route-level object is not merged property-by-property with the global object: if either route-level list is non-empty, the route object is used in its entirety. [#f2]_
The route-level ``ExcludeAllowedFromBlocked`` flag alone does not make an otherwise empty object route-specific.

.. warning::
  1. Security Options are supported for :ref:`static routes <config-route-schema>` only.
     They are not currently supported in :doc:`../features/dynamic-routing`.
  2. :doc:`../features/websockets` requests are evaluated during the WebSocket upgrade, where allowed and blocked lists are enforced before the connection is upgraded.

.. _security-policies:

Policies
--------

The Security middleware invokes every registered :class:`ISecurityPolicy` service for a matched downstream route.
Each policy returns an Ocelot ``Response``; an error response stops the request pipeline and prevents the downstream service from being called.
By default, Ocelot registers one policy, ``IPSecurityPolicy``, through the ``AddOcelotSecurity`` feature helper.

The ``ISecurityPolicy`` contract exposes synchronous and asynchronous entry points:

.. code-block:: csharp

  public interface ISecurityPolicy
  {
      Response Security(DownstreamRoute route, HttpContext context);
      Task<Response> SecurityAsync(DownstreamRoute route, HttpContext context);
  }

The current Security middleware uses the synchronous ``Security`` method.
Implementations should still provide both methods consistently, especially if their asynchronous work needs to be consumed by another component.

Best Practices
^^^^^^^^^^^^^^

An internet-facing gateway should normally use the default :ref:`IP Security Policy <security-ip-policy>` and let it identify the client from ``HttpContext.Connection.RemoteIpAddress``.
The hosting server initializes this property from the transport connection, so a publicly reachable request cannot replace it with a request header.

For a gateway deployed inside a private or container network, or on a corporate local network,
a :ref:`custom IP Security Policy <security-custom-ip-policy>` is appropriate when the surrounding infrastructure provides a trustworthy client-address source that differs from the direct transport peer.
Explicitly enable the required forwarded or custom-header source and validate that the source can be written only by trusted components.
Private network placement alone does not make attacker-controlled request headers trustworthy.

When Ocelot is behind a reverse proxy or load balancer, configure ASP.NET Core's `Forwarded Headers Middleware`_ before Ocelot's Security middleware.
Restrict forwarded-header processing to known proxies or proxy networks, set a finite forward limit, and prevent clients from bypassing the proxy and connecting directly to Ocelot.
The middleware updates ``RemoteIpAddress`` to the trusted forwarded client address, which is then consumed by the default policy without trusting the raw request headers.

``X-Forwarded-For`` and the ``REMOTE_ADDR`` request header are disabled in the default detection strategy.
Enable header-based sources only in a custom policy and only when the deployment guarantees that the headers are created or sanitized by a trusted proxy.
Otherwise, an untrusted caller can impersonate an allowed source address.

If either IP list contains rules and the client address cannot be determined, :ref:`IP Security Policy <security-ip-policy>` fails closed and returns a `403 Forbidden`_ response.
Missing transport information therefore must be treated as a deployment configuration problem rather than as permission to process the request.

.. _security-ip-policy:

IP Security Policy [#f3]_
^^^^^^^^^^^^^^^^^^^^^^^^^
  Class: :class:`IPSecurityPolicy`

:class:`IPSecurityPolicy` is the default built-in service registered for :class:`ISecurityPolicy`.
It reads the client's address, applies ``SecurityOptions``, and returns:

* an :class:`ErrorResponse` if the address is in ``IPBlockedList``;
* an :class:`ErrorResponse` if ``IPAllowedList`` is non-empty and the address is not included;
* an :class:`OkResponse` otherwise.

A blocked or disallowed request receives the standard Ocelot `403 Forbidden`_ response.
If the route has no security options, the policy allows the request.
If either IP list is configured but no client address can be detected, the policy returns an :class:`ErrorResponse`.

By default, client IP detection uses protected virtual helpers in this order:

1. ``RemoteIpAddress`` reads ``HttpContext.Connection.RemoteIpAddress``.
2. ``Loopback`` normalizes IPv6 loopback ``::1`` to ``127.0.0.1``.

The ``GetClientIpAddress`` helper also supports explicitly enabling two fallback sources:

* ``XForwardedFor`` reads the first address from ``X-Forwarded-For`` when ``useXForwardedFor`` is ``true``;
* ``CustomHeaders`` reads ``REMOTE_ADDR`` when ``useCustomHeaders`` is ``true``.

Both optional sources are disabled by default. Regardless of which optional sources are enabled, a detected
``RemoteIpAddress`` remains authoritative and is used before the forwarding and custom-header fallbacks.

``ClientIpAddress`` then provides an ``IPAddress`` value and the detected string.
The ``Security`` method prefers the returned ``IPAddress``; therefore a custom header policy must also override ``ClientIpAddress`` when its detected address should replace ``RemoteIpAddress``.
In the default implementation, ``ClientIpAddress`` returns the connection's ``RemoteIpAddress``.
Use ASP.NET Core's `Forwarded Headers Middleware`_ to process trusted proxy headers and update that connection value before Ocelot's Security middleware runs.

.. caution::
  Do not blindly trust forwarding headers from untrusted clients.
  Configure ASP.NET Core's `Forwarded Headers Middleware`_ so known reverse proxies own the accepted proxy and forwarded header chain.
  A public gateway that trusts arbitrary ``X-Forwarded-For`` values can allow a caller to impersonate an allowed source address.

Custom Policies
^^^^^^^^^^^^^^^
  Interface: :class:`ISecurityPolicy`

Implement :class:`ISecurityPolicy` when the decision is based on data other than the built-in IP rules,
or register a subclass of :class:`IPSecurityPolicy` when only IP detection or evaluation needs to change.

The following policy allows a request only when a required header is present:

.. code-block:: csharp

  using Ocelot.Configuration;
  using Ocelot.Responses;
  using Ocelot.Security;

  public sealed class HeaderSecurityPolicy : ISecurityPolicy
  {
      public Response Security(DownstreamRoute route, HttpContext context)
      {
          return context.Request.Headers.ContainsKey("X-Client-Certificate")
              ? new OkResponse()
              : new ErrorResponse(new SecurityError("A client certificate header is required."));
      }

      public Task<Response> SecurityAsync(DownstreamRoute route, HttpContext context)
          => Task.FromResult(Security(route, context));
  }

Inject a custom policy through the Ocelot builder:

.. code-block:: csharp

  using Ocelot.DependencyInjection;

  builder.Services
      .AddOcelot(builder.Configuration)
      .AddSecurity<HeaderSecurityPolicy>();

``AddSecurity<T>`` replaces the currently registered ``ISecurityPolicy`` services with ``T``.
For code that already works with an ``IServiceCollection``, use the security namespace extension directly:

.. code-block:: csharp

  using Ocelot.Security;

  builder.Services.AddOcelotSecurity<HeaderSecurityPolicy>();

Both registration methods use dependency injection to construct the policy, so constructor dependencies such as ``IHttpContextAccessor`` or ``ILogger<T>`` are available.
The default ``AddOcelot`` registration is additive and uses ``TryAddSingleton``; it does not replace a previously registered default policy or security-options creator.

.. _security-custom-ip-policy:

Custom ``IPSecurityPolicy``
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^
.. _Forwarded: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/Forwarded
.. _X-Forwarded-For: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/X-Forwarded-For

Derive from :class:`IPSecurityPolicy` to preserve its allow-list and block-list evaluation while extending client IP detection.
This example adds support for the standard Forwarded_ header when `X-Forwarded-For`_ has no value:

  .. code-block:: csharp

    using Microsoft.AspNetCore.Http;
    using Ocelot.Security;

    public sealed class ForwardedIPSecurityPolicy : IPSecurityPolicy
    {
        public ForwardedIPSecurityPolicy(IHttpContextAccessor accessor)
            : base(accessor) { }

        protected override IPAddress ClientIpAddress(out string clientIp, HttpContext context = null)
        {
            clientIp = GetClientIpAddress(context,
                useRemoteIpAddress: false,
                useXForwardedFor: true);
            return IPAddress.TryParse(clientIp, out var address)
                ? address : null;
        }

        protected override string XForwardedFor(HttpContext context = null)
        {
            var ip = base.XForwardedFor(context);
            if (!string.IsNullOrWhiteSpace(ip))
                return ip;

            var forwarded = context.Request.Headers["Forwarded"].ToString();
            var first = forwarded.Split(',')[0];
            var forParameter = first.Split(';')
                .Select(value => value.Trim())
                .FirstOrDefault(value =>
                    value.StartsWith("for=", StringComparison.OrdinalIgnoreCase));
            if (forParameter == null)
                return string.Empty;

            var identifier = forParameter[(forParameter.IndexOf('=') + 1)..]
                .Trim()
                .Trim('"');

            if (identifier.StartsWith('['))
            {
                var end = identifier.IndexOf(']');
                return end > 0 ? identifier[1..end] : string.Empty;
            }

            if (IPAddress.TryParse(identifier, out var address))
                return address.ToString();

            var portSeparator = identifier.LastIndexOf(':');
            if (portSeparator > 0 &&
                IPAddress.TryParse(identifier[..portSeparator], out address))
                return address.ToString();

            return string.Empty;
        }
    }

Register it with either ``.AddSecurity<ForwardedIPSecurityPolicy>()`` or ``AddOcelotSecurity<ForwardedIPSecurityPolicy>()``.
The override calls the base method first, preserving the normal ``X-Forwarded-For`` behavior, and only reads ``Forwarded`` as a fallback.
The explicit ``useXForwardedFor: true`` argument is required because raw forwarding headers are not trusted by default.
The ``ClientIpAddress`` override prevents the real transport address from replacing the successfully parsed header address.
The same pattern can be used to override ``CustomHeaders`` for a trusted reverse-proxy header such as ``X-Real-IP``.

.. warning::
  The example trusts client-provided forwarding headers and is suitable only when a trusted reverse proxy strips and
  replaces them and clients cannot access Ocelot directly. For most deployments, prefer `Forwarded Headers Middleware`_
  and the default policy. A custom policy that accepts raw proxy headers from an untrusted network can allow allow-list
  bypass through a spoofed source address.

The protected extension points are:

* ``ClientIpAddress``: choose the final ``IPAddress`` and output string.
* ``GetClientIpAddress``: change the detection strategy or enabled sources.
* ``XForwardedFor``: parse or fall back from forwarded-address data.
* ``RemoteIpAddress``: obtain the transport peer address.
* ``CustomHeaders``: read additional trusted request headers.
* ``Loopback``: normalize a detected loopback address.

Roadmap
-------
The community would be interested in a more flexible security policy system, such as a pluggable pipeline of policies that can be configured per route or globally.

* Evolve current :ref:`IP Security Policy <security-ip-policy>` to support more scenarios including standard Forwarded_ header.
* Add more useful built-in policies, such as :class:`ForwardedIPSecurityPolicy` etc.

.. note::
  1. The roadmap is not a commitment to implement any feature or change.
     It is a summary of the community's current interests and priorities.
  2. Ocelot development team expects breaking changes (aka IBC) to the security system in future major versions,
     so :class:`ISecurityPolicy` service should be used with caution. Therefore, watch for and read the :ref:`release-notes`!

""""

.. [#f1] The ":ref:`Security <security-options>`" feature was requested in issue `628`_, documented in version `20.0`_, and redesigned in issue `1400`_ for version `23.4.1`_.
  :doc:`../features/websockets` support was requested in bug `2403`_ and implemented by pull request `2406`_ for version `25.0`_.
.. [#f2] Global Security Options were requested in issue `2165`_ and released in version `23.4.1`_.
.. [#f3] The protected customization points for IP client-address detection were introduced by pull request `1221`_, and released in version `26.0`_.

.. _403 Forbidden: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/403
.. _Forwarded Headers Middleware: https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer

.. _628: https://github.com/ThreeMammals/Ocelot/issues/628
.. _1221: https://github.com/ThreeMammals/Ocelot/pull/1221
.. _1400: https://github.com/ThreeMammals/Ocelot/issues/1400
.. _2165: https://github.com/ThreeMammals/Ocelot/issues/2165
.. _2403: https://github.com/ThreeMammals/Ocelot/issues/2403
.. _2406: https://github.com/ThreeMammals/Ocelot/pull/2406
.. _20.0: https://github.com/ThreeMammals/Ocelot/releases/tag/20.0.0
.. _23.4.1: https://github.com/ThreeMammals/Ocelot/releases/tag/23.4.1
.. _25.0: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.0
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
