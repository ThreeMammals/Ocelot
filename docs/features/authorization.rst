Authorization
=============
.. contents:: Table of Contents
   :depth: 2
   :local:

About [#f1]_
------------
  Class: :class:`AuthorizationMiddleware`

Ocelot supports claims based authorization which is run post authentication.
This means if you have a route you want to authorize, you can add the following to your route configuration:

.. code-block:: json

  "RouteClaimsRequirement": {
    "UserType": "registered"
  }

In this example, when the :ref:`authorization-middleware` is called, Ocelot will check to see if the user has the claim type ``UserType`` and if the value of that claim is ``"registered"``.
If it isn't then the user will not be authorized and the response will be `403 Forbidden`_.

When a Bearer-authenticated user is missing one or more configured :ref:`Allowed Scopes <authentication-allowed-scopes>`,
Ocelot returns `403 Forbidden`_ and adds an insufficient-scope :ref:`WWW-Authenticate challenge <authentication-www-authenticate>`:

.. code-block:: http

  HTTP/1.1 403 Forbidden
  WWW-Authenticate: Bearer error="insufficient_scope", scope="required:scope"

This challenge describes the required scopes.
It does not change the fact that the request has already been authenticated.

.. _403 Forbidden: https://developer.mozilla.org/en-US/docs/Web/HTTP/Reference/Status/403
.. _claims-authorization:

Claims Authorization [#f2]_
---------------------------
.. _RequireClaim(claimType): https://learn.microsoft.com/dotnet/api/microsoft.aspnetcore.authorization.authorizationpolicybuilder.requireclaim

  Class: `ClaimsAuthorizer <https://github.com/ThreeMammals/Ocelot/blob/develop/src/Authorization/ClaimsAuthorizer.cs>`_

The built-in :class:`ClaimsAuthorizer` evaluates every entry in ``RouteClaimsRequirement`` before allowing the request to continue.
It resolves all values for the configured claim type and rejects the request when the claim is missing or the claims parser returns an error.
After claim presence has been established, it applies one of these value rules:

* **Static value:** a non-empty value that is not a route placeholder must equal at least one claim value.
* **Claim type only:** an empty, ``null``, or whitespace-only configured value requires the claim type but accepts any claim value.
  This is analogous to ASP.NET Core `RequireClaim(claimType)`_.
* **Dynamic value:** a value such as ``"{userId}"`` must match exactly one route placeholder and at least one claim value must equal that placeholder's resolved value.
  A missing or ambiguous placeholder is a configuration error and causes authorization to fail.

For example, the following requirement checks only that ``UserType`` exists, while the ``UserId`` requirement binds the claim to the upstream path placeholder:

.. code-block:: json

  "RouteClaimsRequirement": {
    "UserType": "",
    "UserId": "{userId}"
  }

All configured requirements are combined with logical ``AND`` semantics: every required claim must satisfy its rule.
When the claim contains multiple values, any value matching the configured static or dynamic value is sufficient.

.. note::
  To require a claim type without restricting its value, configure its value as ``null``, ``""``, or whitespace-only.
  Ocelot treats this as the ASP.NET Core :class:`AuthorizationPolicyBuilder` `RequireClaim(claimType)`_ behavior: authorization succeeds only if the principal contains at least one claim of that type, regardless of the claim's value.
  An absent claim still produces `403 Forbidden`_; an empty configured value does not disable the requirement.

.. _authorization-middleware:

Authorization Middleware
------------------------

The `AuthorizationMiddleware <https://github.com/search?q=repo%3AThreeMammals%2FOcelot+AuthorizationMiddleware+language%3AC%23&type=code&l=C%23>`_ is built-in into Ocelot pipeline.

  | Previous private: ``ClaimsToClaimsMiddleware``
  | Previous public: ``PreAuthorizationMiddleware``
  | **This**: ``AuthorizationMiddleware``
  | Next private: ``ClaimsToHeadersMiddleware``
  | Next public: ``PreQueryStringBuilderMiddleware``

.. role::  htm(raw)
    :format: html

So, the closest middlewares are in order of calling:

``ClaimsToClaimsMiddleware`` :htm:`&rarr;` ``PreAuthorizationMiddleware`` :htm:`&rarr;` **AuthorizationMiddleware** :htm:`&rarr;` ``ClaimsToHeadersMiddleware`` :htm:`&rarr;` ``PreQueryStringBuilderMiddleware``

As you may know from the :doc:`../features/middlewareinjection` chapter, the Authorization middleware can be overridden like this:

.. code-block:: csharp

    var app = builder.Build();
    await app.UseOcelot(new OcelotPipelineConfiguration
    {
        AuthorizationMiddleware = async (context, next) =>
        {
            await next.Invoke();
        }
    });
    await app.RunAsync();

**Note!** Do this in very rare cases, because overriding the Authorization middleware means you will lose claims and scopes authorizer through the ``RouteClaimsRequirement`` property of the route.
Another option is preparing before the actual authorization in ``PreAuthorizationMiddleware``, which is public and open to overriding.

.. code-block:: csharp

    await app.UseOcelot(new OcelotPipelineConfiguration
    {
        PreAuthorizationMiddleware = async (context, next) =>
        {
            // Do whatever you want here
            await next.Invoke(); // next is AuthorizationMiddleware
        }
    });

.. _authorization-options-requests:

``OPTIONS`` Requests [#f3]_
---------------------------

``OPTIONS`` requests are not authorized, neither by scopes nor by ``RouteClaimsRequirement``, as long as they are forwarded downstream as ``OPTIONS``.
If the route changes the method with ``DownstreamHttpMethod``, they are authorized as usual.
For more details, refer to the ":ref:`OPTIONS Requests <authentication-options-requests>`" section of the :doc:`../features/authentication` chapter.

.. _authorization-pass-through:

Pass Through Authorization [#f4]_
---------------------------------

  MS Learn: `Configure Windows Authentication in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/security/authentication/windowsauth>`_

Ocelot supports *"pass-through" authorization* for downstream requests by allowing the downstream HTTP handler to use the host/process credentials.
This is controlled by the ``UseCredentials`` option inside :ref:`config-http-handler-options`.

**When to use?**

- Useful when Ocelot and downstream services are deployed in the same trusted network (for example, an intranet or Windows domain environment), and downstream services expect Integrated/Windows authentication (Negotiate/NTLM).
- Useful for scenarios where you don't want to re-issue tokens from the gateway but instead want the gateway to let the underlying transport layer authenticate using the gateway host identity.

**Security implications**

*Pass-through authorization* effectively allows the gateway's process identity to authenticate to downstream services. This is safe only when:

* Ocelot and downstream services are in a trusted network under your control (e.g., a private corporate network, a Docker network).
* You understand the credential flow (Kerberos / NTLM) and have hard requirements for audience and scope.
* You **do not** expose downstream services directly to untrusted networks while using this mode.

.. warning::
  Never enable *pass-through* credentials for arbitrary **public** downstream services.
  Doing so can inadvertently leak host credentials or allow downstream services to authenticate on behalf of the gateway in ways you may not intend.

.. note::
  The ``UseCredentials`` option is applied when Ocelot constructs the :class:`SocketsHttpHandler` for downstream requests.
  The handler is created by the :class:`MessageInvokerPool` implementation.
  If ``UseCredentials`` is enabled for a route (or for a global group of routes), Ocelot configures ``SocketsHttpHandler.Credentials`` on the handler used to talk to that downstream service.

Overriding credentials
^^^^^^^^^^^^^^^^^^^^^^

To customize credential creation (for example, to create credentials per-route based on route :doc:`../features/metadata` or to implement a different credential strategy),
override the ``CreateHandler`` method of :class:`MessageInvokerPool`.

.. code-block:: csharp
  :emphasize-lines: 22

  using Ocelot.Configuration;
  using Ocelot.Logging;
  using Ocelot.Metadata;
  using Ocelot.Requester;

  public class WindowsAuthMessageInvokerPool : MessageInvokerPool
  {
      public WindowsAuthMessageInvokerPool(IDelegatingHandlerFactory handlerFactory, IOcelotLoggerFactory loggerFactory)
          : base(handlerFactory, loggerFactory) { }

      protected override SocketsHttpHandler CreateHandler(DownstreamRoute route)
      {
          var handler = base.CreateHandler(route);
          if (!route.HttpHandlerOptions.UseCredentials)
              return handler;

          var domain = route.GetMetadata<string>("auth/domain");
          var user = route.GetMetadata<string>("auth/user");
          var pswd = route.GetMetadata<string>("auth/password");
          if (!string.IsNullOrEmpty(user))
          {
              handler.Credentials = new NetworkCredential(user, pswd, domain);
          }
          return handler;
      }
  }

Finally, register the custom pool in DI container (replace default):

.. code-block:: csharp
  :emphasize-lines: 5

  using Ocelot.Requester;

  builder.Services
      .AddOcelot(builder.Configuration)
      .Services.AddOcelotRequester<WindowsAuthMessageInvokerPool>();

.. note::
  There is currently no dedicated sample for this feature,
  but you can find a working example in the `WindowsAuthTests <https://github.com/search?q=repo%3AThreeMammals%2FOcelot+WindowsAuthTests&type=code>`_ to borrow ideas from.
  It would also be a good item to add to our :ref:`authorization-roadmap`.

.. _authorization-roadmap:

Roadmap
-------

It would be worth adding the following to the *roadmap*:

* A sample for the *authorization* feature, including :ref:`authorization-middleware` injection, :ref:`Pass Through Authorization <authorization-pass-through>`, and custom credential creation.

""""

.. [#f1] :class:`AuthorizationMiddleware` was introduced in release `1.1`_.
  Pull request 855_ introduced dynamic route placeholders from feature 854_ and was released in version `13.5.1`_.
  Version `15.0.7`_ moved authorization onto the standard ASP.NET Core middleware pipeline.
  The ":ref:`WWW-Authenticate challenges <authentication-www-authenticate>`" support was introduced in pull request 1387_, and released in version `26.0`_.
.. [#f2] :ref:`Claims Authorization <claims-authorization>` began when :class:`ClaimsAuthoriser` was introduced in release `1.1`_.
  Pull request 243_ added support for multiple claims of the same type in release `3.1.6`_.
  In version `26.0`_, pull request 2414_ preserved URL-shaped claim-type keys,
  and pull request 1337_ completes the type-only behavior while ensuring that empty values never bypass the claim-presence check;
  it also added type-only semantics to mimic `RequireClaim(claimType)`_ method behavior.
.. [#f3] The current ``OPTIONS`` authorization behavior results from pull request 2446_, which fixes security advisory `GHSA-3jpf-4rxj-6xx5`_ and is scheduled for release in version `26.0`_.
.. [#f4] The ":ref:`Pass Through Authorization <authorization-pass-through>`" feature was requested in issues [239_, 657_, 2121_], implemented in pull request 1521_, and released as part of version `26.0`_.

.. _GHSA-3jpf-4rxj-6xx5: https://github.com/ThreeMammals/Ocelot/security/advisories/GHSA-3jpf-4rxj-6xx5

.. _854: https://github.com/ThreeMammals/Ocelot/issues/854
.. _239: https://github.com/ThreeMammals/Ocelot/issues/239
.. _657: https://github.com/ThreeMammals/Ocelot/issues/657
.. _2121: https://github.com/ThreeMammals/Ocelot/issues/2121

.. _243: https://github.com/ThreeMammals/Ocelot/pull/243
.. _855: https://github.com/ThreeMammals/Ocelot/pull/855
.. _1337: https://github.com/ThreeMammals/Ocelot/pull/1337
.. _2414: https://github.com/ThreeMammals/Ocelot/pull/2414
.. _1387: https://github.com/ThreeMammals/Ocelot/pull/1387
.. _1521: https://github.com/ThreeMammals/Ocelot/pull/1521
.. _2446: https://github.com/ThreeMammals/Ocelot/pull/2446

.. _1.1: https://github.com/ThreeMammals/Ocelot/releases/tag/1.1.0
.. _3.1.6: https://github.com/ThreeMammals/Ocelot/releases/tag/3.1.6
.. _13.5.1: https://github.com/ThreeMammals/Ocelot/releases/tag/13.5.1
.. _15.0.7: https://github.com/ThreeMammals/Ocelot/releases/tag/15.0.7
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
