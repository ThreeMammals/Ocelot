.. role:: htm(raw)
  :format: html
.. role:: pdf(raw)
  :format: latex pdflatex
.. |SF_label| image:: https://img.shields.io/badge/-Service%20Fabric-AD459F.svg
  :target: https://github.com/ThreeMammals/Ocelot/labels/Service%20Fabric
  :alt: label Service Fabric
  :class: img-valign-textbottom

Service Fabric [#f1]_
=====================
.. contents:: Table of Contents
   :depth: 2
   :local:
.. _break: http://break.do

  | Label: |SF_label|:pdf:`\href{https://github.com/ThreeMammals/Ocelot/labels/Service%20Fabric}{Service Fabric}`
  | Part of: :doc:`../features/servicediscovery`

If you have services deployed in Azure `Service Fabric`_, Ocelot sends requests through the *Service Fabric* Reverse Proxy.
The Reverse Proxy resolves the service, partition, and replica. Ocelot does not query the *Service Fabric* Naming Service or discover replicas directly.

Configuration
-------------

The *Service Fabric* integration is included in Ocelot core under ``src/ServiceFabric/``.
Register the feature with ``AddServiceFabric()``:

.. code-block:: csharp

  using Ocelot.ServiceFabric;

  builder.Services
      .AddOcelot(builder.Configuration)
      .AddServiceFabric();

.. warning::
  If ``"Type": "ServiceFabric"`` option is configured without registering the feature, Ocelot reports a missing service discovery provider during startup.

The most important route setting is ``ServiceName``, composed of the *Service Fabric* application name followed by the specific service name.
The ``ServiceDiscoveryProvider`` in ``GlobalConfiguration`` must point to a reachable *Service Fabric* Reverse Proxy endpoint.
The example below demonstrates a typical configuration.
It assumes that *Service Fabric* is running on ``localhost`` and the Reverse Proxy is enabled in the cluster configuration (``HttpApplicationGateway``) and reachable from Ocelot on its default port, ``19081``.

  The example below is taken from the :ref:`sf-sample`, so please check it if this doesn't make sense!

.. code-block:: json
  :emphasize-lines: 8, 17

  {
    "Routes": [
      {
        "DownstreamScheme": "http",
        "DownstreamPathTemplate": "/api/values",
        "UpstreamPathTemplate": "/EquipmentInterfaces",
        "UpstreamHttpMethod": [ "Get" ],
        "ServiceName": "OcelotServiceApplication/OcelotApplicationService"
      }
    ],
    "GlobalConfiguration": {
      "BaseUrl": "https://ocelot.net",
      "RequestIdKey": "Oc-RequestId",
      "ServiceDiscoveryProvider": {
        "Host": "localhost",
        "Port": 19081,
        "Type": "ServiceFabric"
      }
    }
  }

If you are using stateless or guest exe services, the Reverse Proxy resolves the destination without additional request parameters.
However, if you are using stateful or actor services, you must include the ``PartitionKind`` and ``PartitionKey`` query string values in the client request, e.g.,

.. code-block::

  GET https://ocelot.net/EquipmentInterfaces?PartitionKind=xxx&PartitionKey=xxx

There is no way for Ocelot to determine these values automatically.

The *Service Fabric* provider returns the configured Reverse Proxy host and port as a single destination.
Ocelot does not discover replicas or perform replica health checks.

.. _sf-placeholders:

Placeholders [#f2]_
-------------------

In Ocelot, *placeholders* for variables can be inserted into the ``UpstreamPathTemplate`` and ``ServiceName`` using the format ``{something}``.

.. tip::
  The *placeholder* variable must exist in both the ``DownstreamPathTemplate`` (or ``ServiceName``) and the ``UpstreamPathTemplate``.
  Specifically, the ``UpstreamPathTemplate`` must include all *placeholders* found in the ``DownstreamPathTemplate`` and ``ServiceName``.
  Failure to meet this requirement will prevent Ocelot from starting due to validation errors, which are logged.

Once the validation stage is completed, Ocelot replaces the placeholder values in the ``UpstreamPathTemplate`` with those from the ``DownstreamPathTemplate`` and/or ``ServiceName`` for each processed request.
Thus, the *Service Fabric* :ref:`placeholders <sf-placeholders>` feature operates similarly to the original routing :ref:`routing-placeholders` feature but includes the ``ServiceName`` property in its processing.

Here is an example of the ``version`` *placeholder* in the *Service Fabric* service name.
Given the following `ocelot.json`_:

.. code-block:: json
  :emphasize-lines: 6, 14

  {
    "Routes": [
      {
        "UpstreamPathTemplate": "/api/{version}/{endpoint}",
        "DownstreamPathTemplate": "/{endpoint}",
        "ServiceName": "Service_{version}/Api",
      }
    ],
    "GlobalConfiguration": {
      "BaseUrl": "https://ocelot.net",
      "ServiceDiscoveryProvider": {
        "Host": "localhost",
        "Port": 19081,
        "Type": "ServiceFabric"
      }
    }
  }

When you make Ocelot request:

.. code-block::

  GET https://ocelot.net/api/1.0/products

The *Service Fabric* request will be:

.. code-block::

  GET http://localhost:19081/Service_1.0/Api/products

.. admonition:: Design Note

  Downstream routing uses the same :ref:`routing-placeholders` and :ref:`Query Placeholders <routing-query-placeholders>` pipeline as every other route.

  Using the :class:`DefaultDownstreamPathFormatter`, Ocelot first replaces placeholders and processes the downstream path and query string.
  This includes path-to-query and query-to-path mapping, catch-all query strings, :ref:`query parameter merging <routing-merging-of-query-parameters>`,
  and other upstream routing features such as matching routes by :ref:`Upstream Headers <routing-upstream-headers>`.

  The *Service Fabric* formatter (a.k.a. the :class:`ServiceFabricDownstreamPathFormatter`) then prefixes the normalized downstream path with ``/{ServiceName}``.
  It does not bypass or replace the standard routing transformations.

  This behavior applies when the global provider type is ``ServiceFabric`` and the route has a ``ServiceName``.
  If *Service Fabric* registration is present but a route uses another discovery provider or static ``DownstreamHostAndPorts``,
  the route continues to use the standard downstream URL formatter (a.k.a. the :class:`DefaultDownstreamPathFormatter`) used by the :class:`DownstreamUrlCreatorMiddleware`.

.. _sf-sample:

Sample
------

In order to introduce the *Service Fabric* feature, we have prepared a sample:

  | Project: `samples <https://github.com/ThreeMammals/Ocelot/tree/main/samples>`_ / `ServiceFabric <https://github.com/ThreeMammals/Ocelot/tree/main/samples/ServiceFabric/>`_
  | Solution: `Ocelot.Samples.ServiceFabric.sln <https://github.com/ThreeMammals/Ocelot/tree/main/samples/ServiceFabric/Ocelot.Samples.ServiceFabric.sln>`_

This solution includes the following projects:

- ``Ocelot.Samples.ServiceFabric.ApiGateway.csproj``
- ``Ocelot.Samples.ServiceFabric.DownstreamService.csproj``

Complete instructions for running this solution can be found in the `README.md <https://github.com/ThreeMammals/Ocelot/blob/main/samples/ServiceFabric/README.md>`_ file.

.. note::
  This solution is a demonstration of integration and remains a draft for practical use and Azure deployment.
  The *Service Fabric* feature project is not currently published as a NuGet package.
  Ensure the cluster Reverse Proxy is enabled and reachable from the Ocelot host.

Roadmap
-------

The *Service Fabric* provider and specialized :class:`ServiceFabricDownstreamPathFormatter` are maintained under ``src/ServiceFabric/`` as part of Ocelot core (effective in version `26.0`_).
Call ``AddServiceFabric()`` after ``AddOcelot()`` to enable the feature.

*Service Fabric* routes retain all standard :ref:`routing-placeholders` and :ref:`routing-query-placeholders` transformations; the provider only adds the `Service Fabric`_ Reverse Proxy service-name prefix.

This project does not use the `Service Fabric`_ client SDK and does not discover replicas or perform health checks.
A separate NuGet package may be considered in a future release.
Since version `26.0`_, all development of *Service Fabric* service discovery provider with the goal of publishing a NuGet package is organized and tracked in the epic 2434_.
Applications that rely on *Service Fabric* should expect additional :ref:`breaking changes <breaking-changes>` as that work continues.

""""

.. [#f1] Historically, the ":doc:`../features/servicefabric`" feature is one of Ocelot's earliest and foundational features, first requested in issue `238`_,
  implemented in pull request `242`_, and it was initially released in version `3.1.8`_.
  Version `26.0`_ begins the :doc:`../features/servicefabric` provider upgrade tracked by epic 2434_.
.. [#f2] The ":ref:`Placeholders <sf-placeholders>`" feature was requested in issue `721`_ and implemented by pull request `722`_ as part of version `13.0`_.
  Before version `26.0`_, routing support was partial for :doc:`../features/servicefabric` requests: conditional logic in :class:`DownstreamUrlCreatorMiddleware` bypassed normal routing behavior.
  Pull request 2435_ refactored downstream URL formatting, introduced specialized :class:`ServiceFabricDownstreamPathFormatter`, and added acceptance coverage for :doc:`../features/servicefabric` routing.

.. _Service Fabric: https://learn.microsoft.com/en-us/azure/service-fabric/service-fabric-overview
.. _ocelot.json: https://github.com/ThreeMammals/Ocelot/blob/main/samples/ServiceFabric/ApiGateway/ocelot.json

.. _238: https://github.com/ThreeMammals/Ocelot/issues/238
.. _242: https://github.com/ThreeMammals/Ocelot/pull/242
.. _721: https://github.com/ThreeMammals/Ocelot/issues/721
.. _722: https://github.com/ThreeMammals/Ocelot/pull/722
.. _2434: https://github.com/ThreeMammals/Ocelot/issues/2434
.. _2435: https://github.com/ThreeMammals/Ocelot/pull/2435
.. _3.1.8: https://github.com/ThreeMammals/Ocelot/releases/tag/3.1.8
.. _13.0: https://github.com/ThreeMammals/Ocelot/releases/tag/13.0.0
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
