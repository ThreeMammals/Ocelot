.. _scheme: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/#authentication-scheme
.. _Program: https://github.com/ThreeMammals/Ocelot/blob/main/samples/Basic/Program.cs
.. _401 Unauthorized: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/401
.. _403 Forbidden: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/403

Authentication
==============
.. contents:: Table of Contents
   :depth: 2
   :local:

About
-----
  Class: :class:`AuthenticationMiddleware`

In order to authenticate routes and subsequently use any of Ocelot's claims based features such as authorization or modifying the request with values from the token,
users must register authentication services in their `Program`_ as usual but they provide a `scheme`_ 
(authentication provider key) with each registration e.g.

.. code-block:: csharp

    const string AuthenticationProviderKey = "MyKey"; // aka scheme
    builder.Services
        .AddAuthentication()
        .AddJwtBearer(AuthenticationProviderKey, options =>
        {
            // authentication setup via options initialization
        });

In this example, ``MyKey`` is the `scheme`_ with which this provider has been registered, but for JWT bearer authentication, the scheme is usually ``Bearer``.
We then map this to a route in the configuration using the following :ref:`authentication-options-schema` options:

* ``AuthenticationProviderKey`` is a string, the legacy definition of :ref:`Single Authentication Scheme <authentication-scheme>`.
* ``AuthenticationProviderKeys`` is an array of strings, the recommended definition of :ref:`Multiple Authentication Schemes <authentication-multiple>` feature.

.. _authentication-options-schema:

``AuthenticationOptions`` Schema
--------------------------------

.. _FileAuthenticationOptions: https://github.com/ThreeMammals/Ocelot/blob/main/src/Ocelot/Configuration/File/FileAuthenticationOptions.cs

  Class: `FileAuthenticationOptions`_

The following is the full *authentication* configuration, used in both the :ref:`config-route-schema` and the :ref:`config-dynamic-route-schema`.
Not all of these options need to be configured; however, the ``AuthenticationProviderKeys`` option is mandatory when ``AuthenticationProviderKey`` is absent.

.. code-block:: json

  "AuthenticationOptions": {
    "AllowAnonymous": false, // nullable boolean
    "AllowedScopes": [], // array of strings
    "AuthenticationProviderKey": "", // deprecated! -> use AuthenticationProviderKeys
    "AuthenticationProviderKeys": [], // array of strings
    "BearerErrorDescription": "", // optional description for invalid Bearer credentials
    "BearerRealm": "", // optional Bearer realm
    "BearerResourceMetadata": "", // optional OAuth protected resource metadata URL
    "HideCredentials": false, // remove credential headers before forwarding
    "RequireHttps": false // reject credential-bearing requests over plain HTTP
  }

.. list-table::
  :widths: 25 75
  :header-rows: 1

  * - *Option*
    - *Description*
  * - ``AllowAnonymous``
    - Excludes a route from global *authentication options* by setting it to ``true``.
      If the global option disables authentication by forcibly having a ``true`` value, then at the route level the option can include a route to be authenticated by setting it to ``false``.
      For more details, refer to the ":ref:`Configuration and AllowAnonymous <authentication-configuration>`" section.
  * - ``AllowedScopes``
    - If specified, enables authorization based on the ``scope`` claim after successful authentication by a configured authentication provider.
      For more details, refer to the ":ref:`Allowed Scopes<authentication-allowed-scopes>`" section.
  * - ``AuthenticationProviderKey``
    - Maps a configured authentication provider, identified by a key (scheme), to a route that requires authentication.
      *Note: This option is deprecated—see the warning below.*
      For more details, refer to the ":ref:`Single Authentication Scheme <authentication-scheme>`" section.
  * - ``AuthenticationProviderKeys``
    - Maps all configured authentication providers, identified by their schemes, to a route that requires authentication.
      For more details, refer to the ":ref:`Multiple Authentication Schemes <authentication-multiple>`" section.
  * - ``BearerErrorDescription``
    - Optional description appended to invalid-token Bearer challenges.
  * - ``BearerRealm``
    - Optional realm parameter appended to Bearer challenges.
  * - ``BearerResourceMetadata``
    - Optional `RFC 9728 <https://www.rfc-editor.org/info/rfc9728/>`_ protected-resource metadata URL appended to Bearer challenges.
  * - ``HideCredentials``
    - When ``true``, Ocelot removes ``Authorization`` and ``Proxy-Authorization`` headers before forwarding the request downstream.
      This is recommended when Ocelot validates credentials at the gateway and replaces them with verified identity context.
  * - ``RequireHttps``
    - When ``true``, requests carrying ``Authorization`` or ``Proxy-Authorization`` on an authenticated route must use HTTPS.
      Plain HTTP credential-bearing requests are rejected with `403 Forbidden`_.

.. warning::
  The ``AuthenticationProviderKey`` option is deprecated in version `24.1`_! Use the ``AuthenticationProviderKeys`` array option instead.
  Note that ``AuthenticationProviderKey`` will be removed in version `25.0`_.
  For backward compatibility in version `24.1`_, the ``AuthenticationProviderKey`` option takes precedence over the schemes in the ``AuthenticationProviderKeys`` array.
  If the ``AuthenticationProviderKey`` scheme provider fails, the remaining schemes in the ``AuthenticationProviderKeys`` array will enforce the appropriate authentication providers in the specified order.

.. _authentication-scheme:

Single Authentication Scheme [#f1]_
-----------------------------------

  Option: ``AuthenticationProviderKey``

We map authentication provider to a Route in the configuration e.g.

.. code-block:: json

  "AuthenticationOptions": {
    "AuthenticationProviderKey": "MyKey",
    "AllowedScopes": []
  }

When Ocelot runs it will look at this routes ``AuthenticationProviderKey`` and check that there is an authentication provider registered with the given key.
If there isn't then Ocelot will not start up. If there is then the route will use that provider when it executes.

If a route is authenticated, Ocelot will invoke whatever scheme is associated with it while executing the authentication middleware.
If the request fails authentication, Ocelot returns a HTTP status code `401 Unauthorized`_ and generates a :ref:`WWW-Authenticate challenge <authentication-www-authenticate>`.

.. _authentication-multiple:

Multiple Authentication Schemes [#f2]_
--------------------------------------
.. _multiple authentication schemes: https://learn.microsoft.com/en-us/aspnet/core/security/authorization/limitingidentitybyscheme#use-multiple-authentication-schemes

  Option: ``AuthenticationProviderKeys``

In the real world of ASP.NET Core, apps may need to support multiple types of authentication by a single Ocelot app instance.
To register `multiple authentication schemes`_ (`authentication provider keys <https://github.com/search?q=repo%3AThreeMammals%2FOcelot%20AuthenticationProviderKey&type=code>`_) for each appropriate authentication provider,
use and develop this abstract configuration of two or more schemes:

.. code-block:: csharp

    var DefaultScheme = JwtBearerDefaults.AuthenticationScheme; // Bearer
    builder.Services
        .AddAuthentication()
        .AddJwtBearer(DefaultScheme, options => { /* JWT setup */ })
        // AddJwtBearer, AddCookie, AddIdentityServerAuthentication etc. 
        .AddMyProvider("MyKey", options => { /* Custom auth setup */ });

In this example, the ``MyKey`` and ``Bearer`` schemes represent the keys with which these providers were registered.
We then map these schemes to a route in the configuration as shown below.

.. code-block:: json

  "AuthenticationOptions": {
    "AuthenticationProviderKeys": [ "Bearer", "MyKey" ], // The order matters!
    "AllowedScopes": [],
    "BearerRealm": "api.ocelot.net",
    "BearerErrorDescription": "The access token is invalid",
    "BearerResourceMetadata": "https://api.ocelot.net/.well-known/oauth-protected-resource"
  }

Afterward, Ocelot applies all steps that are specified for ``AuthenticationProviderKey`` as :ref:`Single Authentication Scheme <authentication-scheme>`.
The order of the keys in an array definition does matter! We use a "First One Wins" authentication strategy.

.. note::
  If the request fails authentication, Ocelot returns a HTTP status code `401 Unauthorized`_ and generates a :ref:`WWW-Authenticate challenge <authentication-www-authenticate>`.
  Since version `26.0`_, Ocelot has added support for multiple failed authentication schemes, with ``Basic`` emitted before other schemes and separate challenge fields maintained.

.. _authentication-configuration:

Configuration and ``AllowAnonymous`` [#f3]_
-------------------------------------------

To configure *authentication options* uniformly across all static routes, define them in ``GlobalConfiguration`` section using the :ref:`authentication-options-schema`.
If *authentication options* are specified in both ``GlobalConfiguration`` and a route (i.e., ``AuthenticationProviderKey`` or ``AuthenticationProviderKeys`` are set), the route-level configuration takes precedence.

Excluding a route from global *authentication options* is possible by setting ``AllowAnonymous`` option to ``true``.
This prevents the route from requiring authentication, keeping it open and anonymous.

In the following example:

* The first route is authenticated using the ``MyGlobalKey`` provider's scheme.
* The second route uses the ``MyKey`` provider's scheme.
* The third route is not authenticated.

.. code-block:: json
  :emphasize-lines: 4, 8-11, 15-17, 22-26

  "Routes": [
    {
      // route #1 props...
      "AuthenticationOptions": {}
    },
    {
      // route #2 props...
      "AuthenticationOptions": {
        "AuthenticationProviderKeys": [ "MyKey" ],
        "AllowedScopes": [ "Bob" ]
      }
    },
    {
      // route #3 props...
      "AuthenticationOptions": {
        "AllowAnonymous": true
      }
    }
  ],
  "GlobalConfiguration": {
    "BaseUrl": "http://ocelot.net",
    "AuthenticationOptions": {
      "RouteKeys": [], // empty -> no grouping, thus opts will apply to all routes
      "AuthenticationProviderKeys": [ "MyGlobalKey" ],
      "AllowedScopes": [ "Admin" ]
    }
  }

.. _break: http://break.do

  **Note**: Ocelot performs a per-option merging algorithm to combine route and global ``AuthenticationOptions``.
  If global ``AuthenticationProviderKeys`` are defined together with global ``AllowedScopes``, then route options should be specified as a pair of scheme and scopes; otherwise, a scope should not belong to the global authentication provider.
  Moreover, the route scopes array entirely overrides the global scopes array, so the two collections are not merged but rather interchangeable.

.. _authentication-global-configuration:

Global Configuration [#f4]_
---------------------------

Since the global configuration for static routes has already been described above, here are additional details regarding dynamic routes, whose configuration was not supported in versions prior to `24.1`_.
Starting with version `24.1`_, global and route *authentication options* for :doc:`../features/dynamic-routing` were introduced.
These global options may also be overridden in the ``DynamicRoutes`` configuration section, as defined by the :ref:`config-dynamic-route-schema`.

.. code-block:: json
  :emphasize-lines: 6-9, 18-22

  {
    "DynamicRoutes": [
      {
        "Key": "R1", // optional
        "ServiceName": "my-service",
        "AuthenticationOptions": {
          "AuthenticationProviderKeys": ["MyKey"], // custom authentication provider
          "AllowedScopes": ["my-service"] // require authorization with a 'scope' claim set to the value 'my-service'
        }
      }
    ],
    "GlobalConfiguration": {
      "BaseUrl": "https://ocelot.net",
      "DownstreamScheme": "http",
      "ServiceDiscoveryProvider": {
        // required section for dynamic routing
      },
      "AuthenticationOptions": {
        "RouteKeys": [], // or null, no grouping, thus opts apply to all dynamic routes
        "AuthenticationProviderKeys": ["Bearer"], // use a global JWT bearer auth provider for all discovered services
        "AllowedScopes": ["oc-admin"] // require the global 'scope' claim to gain access to all discovered services
      }
    }
  }

In this configuration, an ``oc-admin`` scope authorization is applied to all implicit dynamic routes by the global ``Bearer`` JWT signing service.
However, for the “my-service” service, authorization with the ``my-service`` scope is applied, and authentication is provided by another source of tokens named ``MyKey``.

.. note::

  1. If the ``RouteKeys`` option is not defined or the array is empty in the global ``AuthenticationOptions``, the global options will apply to all routes.
  If the array contains route keys, it defines a single group of routes to which the global options apply.
  Routes excluded from this group must specify their own route-level ``AuthenticationOptions``.

  2. Prior to version `24.1`_, global and dynamic route ``AuthenticationOptions`` were not available.
  Starting with version `24.1`_, global configuration is supported for both static and dynamic routes.

  3.   Authentication challenge options are merged per option.
  A route-level value overrides the corresponding global value; a missing route-level value inherits the global value.
  For example, a global Bearer realm and route-level Bearer challenge settings can be combined:

  .. code-block:: json

    "GlobalConfiguration": {
      "AuthenticationOptions": {
        "AuthenticationProviderKeys": ["Bearer"],
        "BearerRealm": "api.ocelot.net",
        "BearerResourceMetadata": "https://api.ocelot.net/.well-known/oauth-protected-resource"
      }
    }

  A route can override only the description or HTTPS requirement:

  .. code-block:: json

    "AuthenticationOptions": {
      "BearerErrorDescription": "The route access token is invalid",
      "RequireHttps": true
    }
 
.. _authentication-allowed-scopes:

Allowed Scopes [#f5]_
---------------------

  | Option: ``AllowedScopes``
  | Middleware: :ref:`authorization-middleware`

To set up authorization by scopes from the ``AllowedScopes`` collection, after successful authentication by the middleware and after claims have been transformed,
the authorization middleware in Ocelot retrieves all user claims (from the token) of the '``scope``' type and ensures that the user has at least one of the scopes in the list.
This provides a way to restrict access to a route on a per-scope basis.

.. note::
  Depending on the authentication provider, incoming tokens embed the '``scope``' claim value in the body either as an array or as a single space-separated string of multiple values.
  For instance, :ref:`authentication-identity-server` use an array, whereas most :ref:`authentication-jwt-tokens` providers generate a space-separated list of scopes, in accordance with `RFC 8693`_, as stated in section "`4.2. "scope" (Scopes) Claim`_".
  Since version `24.1`_, Ocelot supports `RFC 8693`_ (OAuth 2.0 Token Exchange) for the ``scope`` claim in the :class:`ScopesAuthorizer` service, also known as the :class:`IScopesAuthorizer` service in the DI container.

.. note::
  Starting with version `24.1`_, specifying global *allowed scopes* is exclusively supported.
  Be cautious when overriding the global ``AllowedScopes`` array with a route-level ``AllowedScopes`` array;
  a combination of the route scheme (``AuthenticationProviderKeys`` array) and its *allowed scopes* might be required, since new *allowed scopes* could belong to another authentication provider's security model.
  For more details, refer to the ":ref:`Configuration and AllowAnonymous <authentication-configuration>`" and ":ref:`Global Configuration <authentication-global-configuration>`" sections.

.. _authentication-options-requests:

``OPTIONS`` Requests [#f6]_
---------------------------
.. _GHSA-3jpf-4rxj-6xx5: https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5

Ocelot does not authenticate or authorize ``OPTIONS`` requests, so that CORS preflight requests, which never carry credentials, can reach the downstream service.
This exemption applies only when the request is forwarded downstream as ``OPTIONS``.
If the route uses :doc:`../features/methodtransformation` and its ``DownstreamHttpMethod`` is another method, for example ``POST``, the ``OPTIONS`` request is authenticated and authorized like any other request.
Otherwise an anonymous client could send ``OPTIONS`` to a protected route and the downstream service would receive an unauthenticated ``POST``.

This behavior was reviewed and corrected after the publication of the `GHSA-3jpf-4rxj-6xx5`_ security advisory.

.. _authentication-jwt-tokens:

JWT Tokens
----------

If you want to authenticate using JWT tokens maybe from a provider like `Auth0 <https://auth0.com/>`_, you can register your authentication middleware as normal e.g.

.. code-block:: csharp

    builder.Services
        .AddAuthentication()
        .AddJwtBearer("Auth0", options =>
        {
            options.Authority = "test";
            options.Audience = "test";
        });
    builder.Services
        .AddOcelot(builder.Configuration);

Then map the authentication provider key to a route in your configuration e.g.

.. code-block:: json

  "AuthenticationOptions": {
    "AuthenticationProviderKeys": ["Auth0"],
  }

**JWT Tokens Docs**

    * Microsoft Learn: `Authentication and authorization in minimal APIs <https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis/security>`_
    * Andrew Lock | .NET Escapades: `A look behind the JWT bearer authentication middleware in ASP.NET Core <https://andrewlock.net/a-look-behind-the-jwt-bearer-authentication-middleware-in-asp-net-core/>`_

.. _authentication-identity-server:

Identity Server Bearer Tokens
-----------------------------

In order to use `IdentityServer <https://github.com/IdentityServer>`_ bearer tokens, register your IdentityServer services as usual in `Program`_ with a `scheme`_ (key).
If you don't understand how to do this, please consult the IdentityServer `documentation <https://identityserver4.readthedocs.io/>`_.

.. code-block:: csharp

    Action<JwtBearerOptions> options = o =>
    {
        o.Authority = "https://whereyouridentityserverlives.com";
        // ...
    };
    builder.Services
        .AddAuthentication()
        .AddJwtBearer("IS4", options);
    builder.Services
        .AddOcelot(builder.Configuration);

Then map the authentication provider key to a route in your configuration e.g.

.. code-block:: json

  "AuthenticationOptions": {
    "AuthenticationProviderKeys": ["IS4"],
  }

Auth0 by Okta
-------------

Yet another identity provider by `Okta <https://www.okta.com/>`_, see `Auth0 Developer Resources <https://developer.auth0.com/>`_.

Add the following, at minimum, to your startup `Program`_:

.. code-block:: csharp

    builder.Services
        .AddAuthentication()
        .AddJwtBearer("Okta", o =>
        {
            var conf = builder.Configuration;
            o.Audience = conf["Authentication:Okta:Audience"]; // Okta Authorization server Audience
            o.Authority = conf["Authentication:Okta:Server"]; // Okta Authorization Issuer URI URL e.g. https://{subdomain}.okta.com/oauth2/{authidentifier}
        });
    builder.Services
        .AddOcelot(builder.Configuration);

    var app = builder.Build();
    await app
        .UseAuthentication()
        .UseOcelot();
    await app.RunAsync();

In order to get Ocelot to view the scope claim from Okta properly, you have to add the following to map the default Okta ``scp`` claim to ``scope``:

.. code-block:: csharp

    // Map Okta "scp" to "scope" claims instead of http://schemas.microsoft.com/identity/claims/scope to allow Ocelot to read/verify them
    JsonWebTokenHandler.DefaultInboundClaimTypeMap.Remove("scp");
    JsonWebTokenHandler.DefaultInboundClaimTypeMap.Add("scp", "scope");

**Okta Notes**

    1. Issue `446`_ contains some code and examples that might help with Okta integration.
    2. Here is documentation for better clarity on claims mapping: `Mapping, customizing, and transforming claims in ASP.NET Core`_.
    3. It is highly advisable to read and understand the :ref:`authentication-warnings` related to the critical changes in authentication when utilizing .NET 8.

.. _authentication-warnings:

Warnings
--------

.. warning::
  .NET 8 introduced a breaking change where ``JwtSecurityToken`` was replaced with ``JsonWebToken`` to enhance performance and reliability.
  Consequently, their handlers were changed ``JwtSecurityTokenHandler`` to ``JsonWebTokenHandler``.
  For a complete understanding of .NET 8 breaking change related to JWT tokens, please refer to the Microsoft Learn documentation: "`Security token events return a JsonWebToken <https://learn.microsoft.com/en-us/dotnet/core/compatibility/aspnet-core/8.0/securitytoken-events>`__".

Links
-----
.. _Mapping, customizing, and transforming claims in ASP.NET Core: https://learn.microsoft.com/en-us/aspnet/core/security/authentication/claims?view=aspnetcore-9.0

* Microsoft Learn: `Overview of ASP.NET Core authentication <https://learn.microsoft.com/en-us/aspnet/core/security/authentication/>`_
* Microsoft Learn: `Authorize with a specific scheme in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/security/authorization/limitingidentitybyscheme>`_
* Microsoft Learn: `Policy schemes in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/security/authentication/policyschemes>`_
* Microsoft Learn: `Mapping, customizing, and transforming claims in ASP.NET Core`_
* Microsoft .NET Blog: `ASP.NET Core Authentication with IdentityServer4 <https://devblogs.microsoft.com/dotnet/asp-net-core-authentication-with-identityserver4/>`_

.. _authentication-pass-through:

Pass Through Authentication [#f7]_
----------------------------------

  MS Learn: `Configure Windows Authentication in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/security/authentication/windowsauth>`_

Ocelot can be configured to pass the running process (or host) credentials to downstream services by using the new ``UseCredentials`` option in :ref:`config-http-handler-options`.
This enables scenarios where downstream services rely on Windows Integrated Authentication or other transport-level credential flows that use the environment identity rather than :ref:`bearer tokens <authentication-identity-server>`.

**How it works**

- The ``UseCredentials`` boolean (in a route's ``HttpHandlerOptions`` or in the global ``HttpHandlerOptions`` group) is consulted at handler construction time.
- Ocelot constructs the downstream handler using the :class:`MessageInvokerPool` implementation. The default implementation (``MessageInvokerPool``) calls its internal ``CreateHandler`` method when the pooled handler is created.
- When ``UseCredentials`` is ``true``, the runtime sets the corresponding ``SocketsHttpHandler.Credentials`` property to the system credentials before issuing requests, allowing the Ocelot client to authenticate to the downstream service using Ocelot's identity.

.. admonition:: Security considerations
  :class: warning

  Passing credentials to downstream services is sensitive.
  Only enable this behavior for trusted networks and when you understand how credentials will be used by downstream endpoints.
  Do not enable this option for arbitrary public downstream services.

Overriding credentials
^^^^^^^^^^^^^^^^^^^^^^

If you need to control or customize how credentials are created (for example to provide a specific :class:`NetworkCredential`,
to read credentials from route :doc:`../features/metadata`, or to implement a custom credential resolution strategy),
override the ``CreateHandler`` method in a custom :class:`MessageInvokerPool` implementation.

.. code-block:: csharp
  :emphasize-lines: 15

    using Ocelot.Configuration;
    using Ocelot.Logging;
    using Ocelot.Requester;

    public class MyMessageInvokerPool : MessageInvokerPool
    {
        public MyMessageInvokerPool(IDelegatingHandlerFactory handlerFactory, IOcelotLoggerFactory loggerFactory)
            : base(handlerFactory, loggerFactory) { }

        protected override SocketsHttpHandler CreateHandler(DownstreamRoute route)
        {
            var handler = base.CreateHandler(route);
            if (route.HttpHandlerOptions.UseCredentials)
            {
                handler.Credentials = new NetworkCredential("user", "password", "DOMAIN");
            }
            return handler;
        }
    }

Register the custom pool in DI container (replace default):

.. code-block:: csharp
  :emphasize-lines: 5

  using Ocelot.Requester;

  builder.Services
      .AddOcelot(builder.Configuration)
      .Services.AddOcelotRequester<MyMessageInvokerPool>();

.. _authentication-www-authenticate:

``WWW-Authenticate`` Header [#f8]_
-----------------------------------
  | About: `WWW-Authenticate header <https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Headers/WWW-Authenticate>`_
  | RFC 9110: `WWW-Authenticate <https://www.rfc-editor.org/info/rfc9110/#section-11.6.1>`_ | `Challenge and Response <https://www.rfc-editor.org/info/rfc9110/#section-11.3>`_
  | MS Learn: `Extract authentication parameters from WWW-Authenticate headers <https://learn.microsoft.com/en-us/entra/msal/dotnet/advanced/extract-authentication-parameters>`_

When authentication fails for an authenticated route, Ocelot asks the registered authentication scheme to challenge the request.
Ocelot preserves the challenge generated by ASP.NET Core and returns it with the upstream response.
If a registered scheme does not emit a challenge, Ocelot falls back to the scheme name.
For example, a missing or invalid Bearer credential may return:

.. code-block:: http

  HTTP/1.1 401 Unauthorized
  WWW-Authenticate: Bearer realm="api.ocelot.net", error="invalid_token", error_description="The access token is invalid"

The challenge can include route-level or global options:

* ``BearerRealm`` adds ``realm``.
* ``BearerErrorDescription`` adds ``error_description`` for invalid Bearer credentials.
* ``BearerResourceMetadata`` adds ``resource_metadata`` for an OAuth protected resource metadata URL.
* ``RequireHttps`` rejects credential-bearing requests on plain HTTP with `403 Forbidden`_.

For multiple failed authentication schemes, Basic schemes are ordered before other schemes.
The challenge values are preserved as separate header values:

.. code-block:: http

  HTTP/1.1 401 Unauthorized
  WWW-Authenticate: Basic realm="api.ocelot.net"
  WWW-Authenticate: Bearer error="invalid_token"

This behavior applies only when Ocelot itself performs authentication.
When Ocelot forwards a response issued by an origin service, it preserves the origin's ``WWW-Authenticate`` header values.
The upstream ``Authorization`` header is forwarded unless ``AuthenticationOptions.HideCredentials`` is enabled.

Roadmap
-------

1. The Ocelot team is rethinking a new version of the ":doc:`../features/administration`" feature, which is closely dependent on authentication.

2. The following authentication and challenge hardening items are not implemented yet:

  * Strip or overwrite spoofable identity headers at ingress, then inject only verified claims:
    ``X-User-Id``, ``X-Scopes``, and deployment-specific identity headers.
  * Redact ``Authorization``, ``Proxy-Authorization``, ``Cookie``, and ``Set-Cookie`` values from logs and tracing.
  * Require TLS for credential-bearing gateway-to-backend hops and fail closed for plaintext credentials.
  * Support explicit OAuth/JWT validation policy checks for issuer, audience, algorithms, key rotation,
    short token lifetime, and fail-closed behavior.
  * Standardize origin and gateway enforcement to avoid double authentication and conflicting challenge realms.
  * Emit and preserve multiple challenge fields consistently across HTTP/1.1 and HTTP/2.

We invite you to add more examples if you have integrated with other identity providers and the integration solution is working.
Please open a "`Show and tell <https://github.com/ThreeMammals/Ocelot/discussions/categories/show-and-tell>`_" discussion in the repository.

""""

.. [#f1] The ":ref:`Single Authentication Scheme <authentication-scheme>`" feature has been an Ocelot artifact for ages. Use the ``AuthenticationProviderKeys`` property instead of ``AuthenticationProviderKey`` one. We support this ``[Obsolete]`` property for backward compatibility and migration reasons. In future releases, the property may be removed as a breaking change.
.. [#f2] The ":ref:`Multiple Authentication Schemes <authentication-multiple>`" feature was requested in issues `740`_, `1580`_ and delivered as a part of `23.0`_ release.
.. [#f3] The global ":ref:`Configuration and AllowAnonymous <authentication-configuration>`" feature for static routes was requested in issues `842`_ and `1414`_, implemented in pull request `2114`_, and officially released in version `24.1`_.
.. [#f4] The ":ref:`Global Configuration <authentication-global-configuration>`" feature for dynamic routes was requested in issues `585`_ and `2316`_, implemented in pull request `2336`_, and released in version `24.1`_.
.. [#f5] The ":ref:`Allowed Scopes <authentication-allowed-scopes>`" feature fully supports `RFC 8693`_ (OAuth 2.0 Token Exchange) for the ``scope`` claim in the ``ScopesAuthorizer`` service, which is part of the :ref:`authorization-middleware`.
  Refer to section `4.2. "scope" (Scopes) Claim`_.
  This enhancement was requested in bug `913`_, fixed in pull request `1478`_, and the patch was rolled out as part of the `24.1`_ release.
.. [#f6] The ``OPTIONS`` exemption was introduced for authentication in version `12.0.1`_ by issue 633_ and pull request 634_, then extended to authorization in version `13.5.1`_ by issue 993_ and pull request 996_.
  The ``DownstreamHttpMethod`` transformation was added in version `14.0.8`_.
  Together, these features allowed an unauthenticated ``OPTIONS`` request to be transformed into another downstream method, so versions from `14.0.8`_ through `25.0.3`_ were affected by advisory `GHSA-3jpf-4rxj-6xx5`_.
  Pull request 2446_ fixes the bypass and is scheduled for release in version `26.0`_.
.. [#f7] The ":ref:`Pass Through Authentication <authentication-pass-through>`" feature was requested in issues [239_, 657_, 2121_], implemented in pull request 1521_, and released as part of version `26.0`_.
.. [#f8] The ":ref:`WWW-Authenticate Header <authentication-www-authenticate>`" feature was introduced in pull request 1387_, and released in version `26.0`_.

.. _RFC 8693: https://datatracker.ietf.org/doc/html/rfc8693
.. _4.2. "scope" (Scopes) Claim: https://datatracker.ietf.org/doc/html/rfc8693#name-scope-scopes-claim

.. _239: https://github.com/ThreeMammals/Ocelot/issues/239
.. _446: https://github.com/ThreeMammals/Ocelot/issues/446
.. _585: https://github.com/ThreeMammals/Ocelot/issues/585
.. _633: https://github.com/ThreeMammals/Ocelot/issues/633
.. _657: https://github.com/ThreeMammals/Ocelot/issues/657
.. _740: https://github.com/ThreeMammals/Ocelot/issues/740
.. _842: https://github.com/ThreeMammals/Ocelot/issues/842
.. _913: https://github.com/ThreeMammals/Ocelot/issues/913
.. _993: https://github.com/ThreeMammals/Ocelot/issues/993
.. _1414: https://github.com/ThreeMammals/Ocelot/issues/1414
.. _1580: https://github.com/ThreeMammals/Ocelot/issues/1580
.. _2121: https://github.com/ThreeMammals/Ocelot/issues/2121
.. _2316: https://github.com/ThreeMammals/Ocelot/issues/2316

.. _634: https://github.com/ThreeMammals/Ocelot/pull/634
.. _996: https://github.com/ThreeMammals/Ocelot/pull/996
.. _1387: https://github.com/ThreeMammals/Ocelot/pull/1387
.. _1478: https://github.com/ThreeMammals/Ocelot/pull/1478
.. _1521: https://github.com/ThreeMammals/Ocelot/pull/1521
.. _2114: https://github.com/ThreeMammals/Ocelot/pull/2114
.. _2446: https://github.com/ThreeMammals/Ocelot/pull/2446
.. _2336: https://github.com/ThreeMammals/Ocelot/pull/2336

.. _12.0.1: https://github.com/ThreeMammals/Ocelot/releases/tag/12.0.1
.. _13.5.1: https://github.com/ThreeMammals/Ocelot/releases/tag/13.5.1
.. _14.0.8: https://github.com/ThreeMammals/Ocelot/releases/tag/14.0.8
.. _23.0: https://github.com/ThreeMammals/Ocelot/releases/tag/23.0.0
.. _24.1: https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
.. _25.0: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.0
.. _25.0.2: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.2
.. _25.0.3: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.3
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
