.. _ocelot.json: https://github.com/ThreeMammals/Ocelot/blob/develop/samples/Basic/ocelot.json
.. _Program: https://github.com/ThreeMammals/Ocelot/blob/develop/samples/Configuration/Program.cs
.. _ConfigurationBuilderExtensions: https://github.com/ThreeMammals/Ocelot/blob/develop/src/DependencyInjection/ConfigurationBuilderExtensions.cs
.. _ConfigurationExtensions: https://github.com/ThreeMammals/Ocelot/blob/develop/src/DependencyInjection/ConfigurationExtensions.cs
.. _Consul: https://www.consul.io/
.. _KV Store: https://developer.hashicorp.com/consul/docs/dynamic-app-config/kv

Configuration
=============
.. contents:: Table of Contents
   :depth: 2
   :local:

An example configuration can be found here in `ocelot.json`_.
There are two major sections to the configuration: an array of ``Routes`` and a ``GlobalConfiguration`` sections:

.. code-block:: json

  {
    "Routes": [],
    "GlobalConfiguration": {}
  }

From the :doc:`../introduction/gettingstarted` chapter and its :ref:`getstarted-configuration` section, you may already know that there are four total configuration sections:

.. code-block:: json

  {
    "Routes": [], // static routes
    "DynamicRoutes": [],
    "Aggregates": [], // BFF
    "GlobalConfiguration": {}
  }

.. list-table::
    :widths: 25 75
    :header-rows: 1

    * - *Section*
      - *Description*
    * - ``Routes`` with :ref:`config-route-schema`
      - The static objects that tell Ocelot how to treat an upstream request.
        Once static routes have been loaded during gateway startup, in general, they cannot be changed during the lifetime of the app instance, with a few exceptional use cases.
    * - ``DynamicRoutes`` with :ref:`config-dynamic-route-schema`
      - This section enables dynamic routing when using a :doc:`../features/servicediscovery` provider.
        Please refer to the :doc:`../features/dynamic-routing` docs for more details.
    * - ``Aggregates`` with :ref:`config-aggregate-route-schema`
      - This section allows specifying aggregated routes that compose multiple normal routes and map their responses into one JSON object.
        It allows you to start implementing a *Back-end For a Front-end* (BFF) type architecture with Ocelot.
        Please refer to the :doc:`../features/aggregation` chapter for more details.
    * - ``GlobalConfiguration`` with :ref:`config-global-configuration-schema`
      - This section is a bit hacky and allows overrides of static route-specific settings.
        It is useful if you do not want to manage lots of route-specific settings.

To fully understand all configuration capabilities, we recommend reading all sections below.

.. _config-route-schema:

Route Schema
------------

.. _FileRoute: https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileRoute.cs

    Class: `FileRoute`_

Here is the complete route configuration, also known as the *"route schema,"* of top-level properties.
You do not need to set all of these things, but this is everything that is available at the moment.

.. code-block:: json

    {
      "AddClaimsToRequest": {}, // dictionary
      "AddHeadersToRequest": {}, // dictionary
      "AddQueriesToRequest": {}, // dictionary
      "AuthenticationOptions": {}, // object
      "ChangeDownstreamPathTemplate": {}, // dictionary
      "DangerousAcceptAnyServerCertificateValidator": false,
      "DelegatingHandlers": [], // array of strings
      "DownstreamHeaderTransform": {}, // dictionary
      "DownstreamHostAndPorts": [], // array of FileHostAndPort
      "DownstreamHttpMethod": "",
      "DownstreamHttpVersion": "",
      "DownstreamHttpVersionPolicy": "",
      "DownstreamPathTemplate": "",
      "DownstreamScheme": "",
      "CacheOptions": {}, // object
      "FileCacheOptions": {}, // deprecated! -> use CacheOptions
      "HttpHandlerOptions": {}, // object
      "Key": "",
      "LoadBalancerOptions": {}, // object
      "Metadata": {}, // dictionary
      "Priority": 1, // integer
      "QoSOptions": {}, // object
      "RateLimitOptions": {}, // object
      "RequestIdKey": "",
      "RouteClaimsRequirement": {}, // dictionary
      "RouteIsCaseSensitive": false,
      "SecurityOptions": {}, // object
      "ServiceName": "",
      "ServiceNamespace": "",
      "Timeout": 0, // nullable integer
      "UpstreamHeaderTemplates": {}, // dictionary
      "UpstreamHeaderTransform": {}, // dictionary
      "UpstreamHost": "",
      "UpstreamHttpMethod": [], // array of strings
      "UpstreamPathTemplate": ""
    },

The actual route schema with all the properties can be found in the C# `FileRoute`_ class.

  **Note**: The `old schema <https://github.com/ThreeMammals/Ocelot/blob/24.1.0/src/Ocelot/Configuration/File/FileRoute.cs#L40-L41>`__ ``FileCacheOptions`` section is deprecated in version `24.1`_!
  Use ``CacheOptions`` instead of ``FileCacheOptions``! Note that ``FileCacheOptions`` will be removed in version `25.0`_!
  For backward compatibility in version `24.1`_, the ``FileCacheOptions`` section takes precedence over the ``CacheOptions`` section.

.. _config-dynamic-route-schema:

Dynamic Route Schema
--------------------

.. _FileDynamicRoute: https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileDynamicRoute.cs

    Class: `FileDynamicRoute`_

Here is the complete dynamic route configuration, also known as the *"dynamic route schema,"* of top-level properties.

.. code-block:: json

    {
      "AuthenticationOptions": {},
      "CacheOptions": {},
      "DownstreamHttpVersion": "",
      "DownstreamHttpVersionPolicy": "",
      "HttpHandlerOptions": {},
      "LoadBalancerOptions": {},
      "Metadata": {}, // dictionary
      "QoSOptions": {},
      "RateLimitRule": {}, // deprecated! -> use RateLimitOptions
      "RateLimitOptions": {},
      "ServiceName": "",
      "ServiceNamespace": "",
      "Timeout": 0 // nullable integer
    }

The actual dynamic route schema with all the properties can be found in the C# `FileDynamicRoute`_ class.

  **Note 1**: The `old schema <https://github.com/ThreeMammals/Ocelot/blob/24.1.0/src/Ocelot/Configuration/File/FileDynamicRoute.cs#L8-L9>`_ ``RateLimitRule`` section is deprecated in version `24.1`_!
  Use ``RateLimitOptions`` instead of ``RateLimitRule``! Note that ``RateLimitRule`` will be removed in version `25.0`_!
  For backward compatibility in version `24.1`_, the ``RateLimitRule`` section takes precedence over the ``RateLimitOptions`` section.

  **Note 2**: The following options were not supported in versions prior to `24.1`_ for overriding globally configured options: ``AuthenticationOptions``, ``CacheOptions``, ``HttpHandlerOptions``, ``LoadBalancerOptions``, ``QoSOptions``, ``RateLimitOptions``, ``ServiceNamespace``, and ``Timeout``.
  Starting with version `24.1`_, both global and route-level options for :doc:`../features/dynamic-routing` were introduced.
  For a clearer understanding of the changes, refer to the `previous schema (version 24.0) <https://ocelot.readthedocs.io/en/24.0/features/configuration.html#dynamic-route-schema>`_.

.. _config-aggregate-route-schema:

Aggregate Route Schema
----------------------

.. _FileAggregateRoute: https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileAggregateRoute.cs

    Class: `FileAggregateRoute`_

Here is the complete aggregated route configuration, also known as the *"aggregate route schema,"* of top-level properties.

.. code-block:: json

    {
      "Aggregator": "",
      "Priority": 1, // integer
      "RouteIsCaseSensitive": false,
      "RouteKeys": [], // array of strings
      "RouteKeysConfig": [], // array of AggregateRouteConfig
      "UpstreamHeaderTemplates": {}, // dictionary
      "UpstreamHost": "",
      "UpstreamHttpMethod": [], // array of strings
      "UpstreamPathTemplate": ""
    }

The actual aggregated route schema with all the properties can be found in the C# `FileAggregateRoute`_ class.

.. _config-global-configuration-schema:

Global Configuration Schema
---------------------------

.. _FileGlobalConfiguration: https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileGlobalConfiguration.cs

    Class: `FileGlobalConfiguration`_

Here is the complete global configuration, also known as the *"global configuration schema,"* of top-level properties.

.. code-block:: json

    {
      "AuthenticationOptions": {},
      "BaseUrl": "",
      "CacheOptions": {},
      "DownstreamHeaderTransform": {}, // dictionary
      "DownstreamHosts": {}, // dictionary
      "DownstreamHttpVersion": "",
      "DownstreamHttpVersionPolicy": "",
      "DownstreamScheme": "",
      "DynamicRouting": {},
      "HttpHandlerOptions": {},
      "LoadBalancerOptions": {},
      "Metadata": {}, // dictionary
      "MetadataOptions": {},
      "QoSOptions": {},
      "RateLimitOptions": {},
      "RequestIdKey": "",
      "SecurityOptions": {},
      "ServiceDiscoveryProvider": {},
      "Timeout": 0, // nullable integer
      "UpstreamHeaderTransform": {}, // dictionary
      "UpstreamHttpMethod": [] // array of strings
    }

The actual global configuration schema with all the properties can be found in the C# `FileGlobalConfiguration`_ class.

  **Note 1**: The following global options were not supported in versions prior to `24.1`_ for overriding in the :ref:`config-dynamic-route-schema`: ``AuthenticationOptions``, ``CacheOptions``, ``HttpHandlerOptions``, ``LoadBalancerOptions``, ``QoSOptions``, ``RateLimitOptions``, and ``Timeout``.
  Moreover, these global options were not available in versions prior to `24.1`_ for static routes, as stated in issue `585`_.
  Starting with version `24.1`_, both static and dynamic route *global* options are fully supported.
  For a clearer understanding of the changes, refer to the :ref:`config-dynamic-route-schema` and related notes.

  **Note 2**: The ``DownstreamHeaderTransform`` and ``UpstreamHeaderTransform`` global options were introduced in version `24.1`_, but they are available only for static routes.

  **Note 3**: The ``UpstreamHttpMethod`` global option applies only to :ref:`config-aggregate-route-schema` (aggregates), and it is merged with the aggregate route's own ``UpstreamHttpMethod`` values.
  If both are empty, the ``GET`` method is used by default. See the ":ref:`Upstream HTTP Methods<agg-upstream-http-methods>`" section of the :doc:`../features/aggregation` feature for details.
  The ``UpstreamHttpMethod`` global option was introduced in version `26.0`_, but as mentioned, it applies only to aggregate routes.

  **Note 4**: The ``DynamicRouting`` options are described by the :ref:`dr-dynamic-routing-schema` (class :class:`FileDynamicRoutingOptions`) and configure the dynamic router selected for :doc:`service-discovery <../features/servicediscovery>` routes.
  They were introduced in version `26.0`_.

  **Note 5**: The ``DownstreamHosts`` global option defines the aliases of downstream hosts, which are described in the :ref:`config-downstream-hosts` section.
  It was introduced in version `26.0`_, and it is available only for static routes.

.. _config-overview:

Configuration Overview
----------------------

:doc:`../features/dependencyinjection` of the *Configuration* feature in Ocelot allows you to extend, manage, and build Ocelot Core *configuration* **before** the stage of building ASP.NET Core services.

To configure the Ocelot Core and services, use the following abstract program-structure, which must be presented in your `Program`_:

1. **Create application builder**: The ``Microsoft.AspNetCore.Builder.WebApplication`` has three overloaded versions of the ``CreateBuilder()`` methods.
   Our recommendation is to utilize arguments possibly coming from terminal sessions into an app host; thus, use the ``CreateBuilder(args)`` method.

  .. code-block:: csharp

      var builder = WebApplication.CreateBuilder(args);

2. **Set up the configuration builder**: Utilize the ``WebApplicationBuilder.Configuration`` property, which returns a ``ConfigurationManager`` object implementing the target ``IConfigurationBuilder`` interface.

  .. code-block:: csharp

      builder.Configuration.AddOcelot(...);

3. **Forward configuration to the Ocelot builder**: The ``Ocelot.DependencyInjection.ServiceCollectionExtensions`` class has three overloaded versions of the ``AddOcelot(IServiceCollection)`` methods, which return an ``IOcelotBuilder`` object.

  .. code-block:: csharp

      builder.Services.AddOcelot(builder.Configuration);

4. **Finish the app setup**, add middlewares, and finally run the application: Let's write the final algorithm.

  .. code-block:: csharp

      var builder = WebApplication.CreateBuilder(args); // step 1
      builder.Configuration.AddOcelot(...); // step 2
      builder.Services.AddOcelot(builder.Configuration); // step 3

      // Step 4
      var app = builder.Build();
      await app.UseOcelot();
      await app.RunAsync();

For comprehensive documentation of configuration DI-extensions, please refer to the :ref:`di-configuration-overview` section in the :doc:`../features/dependencyinjection` chapter.

.. _config-multiple-environments:

Multiple Environments
---------------------

Like any other ASP.NET Core project Ocelot supports configuration file names such as ``appsettings.dev.json``, ``appsettings.test.json`` etc.
In order to implement this add the following to you:

.. code-block:: csharp
  :emphasize-lines: 4,5,7

    var builder = WebApplication.CreateBuilder(args);
    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddJsonFile("ocelot.json") // primary config file
        .AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json");
    builder.Services
        .AddOcelot(builder.Configuration);

Ocelot will now use the environment specific configuration and fall back to `ocelot.json`_ if there isn't one.
Another version of the configuration above, which is based on configuration providers, is the following:

.. code-block:: csharp
  :emphasize-lines: 4,6,7,9

    var builder = WebApplication.CreateBuilder(args);
    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddOcelot() // single ocelot.json file without environment one
        // or
        .AddOcelot(builder.Environment)
        .AddJsonFile($"ocelot.{builder.Environment.EnvironmentName}.json");
    builder.Services
        .AddOcelot(builder.Configuration);

You also need to set the corresponding ``ASPNETCORE_ENVIRONMENT`` variable.

    **Note 1**: More info on configuration can be found in the ASP.NET Core documentation:

    * `Use multiple environments in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/fundamentals/environments>`_
    * `Configuration in ASP.NET Core <https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/>`_

    **Note 2**: Calling the following configuration methods is rudimentary in ASP.NET Core because of internal encapsulation in the default builder, aka ``CreateBuilder(args)`` method.

    .. code-block:: csharp
      :emphasize-lines: 3,4,5

        var builder = WebApplication.CreateBuilder(args);
        builder.Configuration
            .AddJsonFile("appsettings.json", true, true) // not required
            .AddJsonFile($"appsettings.{builder.Environment.EnvironmentName}.json", true, true) // not required
            .AddEnvironmentVariables() // not required
            // ...

    This is explained in the `Default application configuration sources <https://learn.microsoft.com/en-us/aspnet/core/fundamentals/configuration/?view=aspnetcore-9.0#default-application-configuration-sources>`_ docs; thus, remove these optional methods.

.. _config-merging-files:

Merging Files [#f1]_
--------------------
.. _Ocelot.Samples.Configuration: https://github.com/ThreeMammals/Ocelot/blob/develop/samples/Configuration/

  **Sample**: `Ocelot.Samples.Configuration`_

This feature allows users to have multiple configuration files to make managing large configurations easier.

Rather than directly adding the configuration e.g., using ``AddJsonFile("ocelot.json")``, you can achieve the same result by invoking ``AddOcelot()`` as shown below:

.. code-block:: csharp
  :emphasize-lines: 3

    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddOcelot(builder.Environment); // will skip environment file

In this scenario, Ocelot will look for any files that match the pattern ``^ocelot\.(.*?)\.json$`` as the regular expression and then merge these together.
The environment file will be skipped aka ``ocelot.{builder.Environment.EnvironmentName}.json``.
If you want to set the ``GlobalConfiguration`` property, you must have a file called ``ocelot.global.json``.

The way Ocelot merges the files is basically load them, loop over them, skip environment file, add any ``Routes``, add any ``AggregateRoutes`` and if the file is called ``ocelot.global.json`` add the ``GlobalConfiguration`` aswell as any ``Routes`` or ``AggregateRoutes``.
Ocelot will then save the merged configuration to a file called `ocelot.json`_ and this will be used as the source of truth while Ocelot is running.

  **Note 1**: Currently, validation occurs only during the final merging of configurations in Ocelot.
  It's essential to be aware of this when troubleshooting issues.
  We recommend thoroughly inspecting the contents of the ``ocelot.json`` file if you encounter any problems.

  **Note 2**: The Merging feature is operational only during the application's startup.
  Consequently, the merged configuration in ``ocelot.json`` remains static post-merging and startup.
  Once the Ocelot application has started, you cannot call the ``AddOcelot`` method, nor can you employ the merging feature within ``AddOcelot``.
  If you still require on-the-fly updating of the primary configuration file, ``ocelot.json``, please refer to the :ref:`config-react-to-changes` section.
  Additionally, note that merging partial configuration files (such as ``ocelot.*.json``) on the fly using :doc:`../features/administration` API is not currently implemented.

  **Note 3**: An alternative to static merged configurations could be the construction of the ``FileConfiguration`` object before passing it as an argument to the :ref:`di-configuration-addocelot-methods` method.
  Refer to the :ref:`config-build-from-scratch` subsection for details.

Keep files in a folder
^^^^^^^^^^^^^^^^^^^^^^

You can also give Ocelot a specific path to look in for the configuration files as shown below:

.. code-block:: csharp
  :emphasize-lines: 3

    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddOcelot("/my/folder", builder.Environment); // happy path

Ocelot needs the ``builder.Environment`` so it knows to exclude any environment-specific files from the merging algorithm, such as ``ocelot.{builder.Environment.EnvironmentName}.json``.

.. _config-merging-tomemory:

Merging files to memory [#f2]_
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

By default, Ocelot writes the merged configuration to disk as `ocelot.json`_ (the primary configuration file) by adding the file to the ASP.NET configuration provider.

If your web server lacks write permissions for the configuration folder, you can instruct Ocelot to use the merged configuration directly from memory.
Here's how:

.. code-block:: csharp
  :emphasize-lines: 5

    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        // It implicitly calls ASP.NET AddJsonStream extension method for IConfigurationBuilder
        // .AddJsonStream(new MemoryStream(Encoding.UTF8.GetBytes(json)));
        .AddOcelot(builder.Environment, MergeOcelotJson.ToMemory);

This feature proves exceptionally valuable in cloud environments like Azure, AWS, and GCP, especially when the app lacks sufficient write permissions to save files.
Furthermore, within Docker container environments, permissions can be scarce, necessitating substantial DevOps efforts to enable file write operations.
Therefore, save time by leveraging this feature!

.. _config-merging-recipes:

Post merging recipes
^^^^^^^^^^^^^^^^^^^^^

  **Sample**: `Ocelot.Samples.Configuration`_

Once the ``ocelot.*.json`` files have been merged, either to the `ocelot.json <https://github.com/ThreeMammals/Ocelot/blob/develop/samples/Configuration/ocelot-configuration/ocelot.json>`__ file on disk or in memory
(see :ref:`Merging files to memory <config-merging-tomemory>`), Ocelot exposes two families of extension methods that let you inspect the resulting configuration directly from your `Program`_ file:

* The ``Ocelot*`` extension methods of the ``IConfiguration`` interface, declared in the `ConfigurationExtensions`_ class, which navigate the ASP.NET ``IConfiguration``/``IConfigurationSection`` tree.
* The ``OcelotJ*`` extension methods of the ``IConfigurationBuilder`` interface, declared in the `ConfigurationBuilderExtensions`_ class, which operate on the merged configuration as Newtonsoft's ``JObject``/``JToken`` graph. The ``J`` in the naming prefix stands for Newtonsoft's ``J*`` (``JObject``/``JToken``/``JArray``/``JProperty``) types returned or consumed by these methods, as opposed to the ``IConfiguration``-based ``Ocelot*`` methods above.

.. note::
  The ``builder.Configuration`` property (of type ``ConfigurationManager``) implements both the ``IConfiguration`` and ``IConfigurationBuilder`` interfaces.
  Therefore, all the helpers below can be invoked on that very same ``configuration`` variable, regardless of which interface declares them.

Below are a few general-purpose recipes.
For recipes dedicated to reading custom, non-schema properties and options, which is the primary scenario this merging feature was designed to support,
see the :ref:`Extend with Custom Properties <config-custom-properties>` section.

**Reading well-known sections via** ``IConfiguration``:

.. code-block:: csharp

  var configuration = builder.Configuration;
  var ocRoot = configuration.OcelotRoot(); // IConfigurationRoot of the merged configuration
  var ocRoutes = configuration.OcelotRoutes(); // "Routes" section
  var ocGlobal = configuration.OcelotGlobalConfiguration(); // "GlobalConfiguration" section
  var baseUrl = configuration.OcelotGlobalProperty<string>(nameof(FileGlobalConfiguration.BaseUrl));

**Finding a route by** ``UpstreamPathTemplate`` **or** ``Key``:

.. code-block:: csharp

  var routeWeather = configuration.OcelotRoute("/weather/current/{city}"); // by UpstreamPathTemplate, case sensitive
  var routePosts = configuration.OcelotRoute(key: "R3"); // by Key, case sensitive

**Reading the merged JSON via** ``IConfigurationBuilder`` **using Newtonsoft's** ``JObject``/``JToken``:

.. code-block:: csharp

  string otJson = configuration.OcelotJson(); // JSON text of the merged ocelot.json
  JObject jRoot = configuration.OcelotJObject(); // same as JObject.Parse(otJson)
  JArray jRoutes = configuration.OcelotJRoutes();
  JObject jWeather = configuration.OcelotJRoute("/weather/current/{city}"); // case insensitive by default

Browse the full `Program`_.cs file of the `Ocelot.Samples.Configuration`_ sample app, described in the :ref:`config-sample` section, for more end-to-end recipes.

.. _config-reload-on-change:

Reload On Change
----------------

Ocelot supports reloading the JSON configuration file on change.
For instance, the following will recreate Ocelot internal configuration when the `ocelot.json`_ file is updated manually:

.. code-block:: csharp
  :emphasize-lines: 3

    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddOcelot("ocelot.json", reloadOnChange: true);

.. _break: http://break.do

  **Note**: Starting from version `23.2`_, most :ref:`di-configuration-addocelot-methods` include optional ``bool?`` arguments, specifically ``optional`` and ``reloadOnChange``.
  Therefore, you have the flexibility to provide these arguments when invoking the native `AddJsonFile method <https://learn.microsoft.com/en-us/dotnet/api/microsoft.extensions.configuration.jsonconfigurationextensions.addjsonfile?view=net-9.0-pp#microsoft-extensions-configuration-jsonconfigurationextensions-addjsonfile(microsoft-extensions-configuration-iconfigurationbuilder-system-string-system-boolean-system-boolean)>`_ during the final configuration step (see `AddOcelotJsonFile <https://github.com/search?q=repo%3AThreeMammals%2FOcelot%20AddOcelotJsonFile&type=code>`_ implementation).

We recommend using the :ref:`di-configuration-addocelot-methods` to control reloading, rather than relying on the framework's ``AddJsonFile`` method.
For example:

.. code-block:: csharp
  :emphasize-lines: 4,13-16

    // Old solution based on native framework functionality
    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddJsonFile(ConfigurationBuilderExtensions.PrimaryConfigFile, optional: false, reloadOnChange: true);

    var config = builder.Configuration;
    var env = builder.Environment;
    var mergeTo = MergeOcelotJson.ToFile; // ToMemory
    var folder = "/My/folder";
    var configuration = new FileConfiguration(); // read from anywhere and initialize

    // Advanced solutions based on Ocelot functionality
    config.AddOcelot(env, mergeTo, optional: false, reloadOnChange: true); // with environment and merging type
    config.AddOcelot(folder, env, mergeTo, optional: false, reloadOnChange: true); // with folder, environment and merging type
    config.AddOcelot(configuration, optional: false, reloadOnChange: true); // with configuration object created by your own
    config.AddOcelot(configuration, env, mergeTo, optional: false, reloadOnChange: true); // with configuration object, environment and merging type

Examining the code within the ``ConfigurationBuilderExtensions`` class would be helpful for gaining a better understanding of the signatures of the overloaded :ref:`di-configuration-addocelot-methods`.

.. _config-react-to-changes:

React to Changes
----------------

Resolve ``IOcelotConfigurationChangeTokenSource`` interface from the DI container if you wish to react to changes to the Ocelot configuration via the :ref:`administration-api` or `ocelot.json`_ being reloaded from the disk.

You may either poll the change token's ``IChangeToken.HasChanged`` property, or register a callback with the ``RegisterChangeCallback`` method.

  **How to poll** is explained here:

  .. code-block:: csharp

      public class ConfigurationNotifyingService : BackgroundService
      {
          private readonly IOcelotConfigurationChangeTokenSource _tokenSource;
          private readonly ILogger _logger;

          public ConfigurationNotifyingService(IOcelotConfigurationChangeTokenSource tokenSource, ILogger logger)
          {
              _tokenSource = tokenSource;
              _logger = logger;
          }

          protected override async Task ExecuteAsync(CancellationToken stoppingToken)
          {
              while (!stoppingToken.IsCancellationRequested)
              {
                  if (_tokenSource.ChangeToken.HasChanged)
                  {
                      _logger.LogInformation("Configuration has changed");
                  }
                  await Task.Delay(1000, stoppingToken);
              }
          }
      }

  **How to register a callback** is explained here:

  .. code-block:: csharp

      public sealed class MyConfigurationNotifying : IDisposable
      {
          private readonly IOcelotConfigurationChangeTokenSource _tokenSource;
          private readonly IDisposable _callbackHolder;

          public MyConfigurationNotifying(IOcelotConfigurationChangeTokenSource tokenSource)
          {
              _tokenSource = tokenSource;
              _callbackHolder = tokenSource.ChangeToken
                  .RegisterChangeCallback(_ => Console.WriteLine("Configuration has changed"), null);
          }

          public void Dispose() => _callbackHolder.Dispose();
      }

Store in `Consul`_
------------------

As a developer, if you have enabled :doc:`../features/servicediscovery` with `Consul`_ support in Ocelot, you may choose to manage your configuration saving to the *Consul* `KV store`_.

Beyond the traditional methods of storing configuration in a file vs folder (:ref:`config-merging-files`), or in-memory (:ref:`config-merging-tomemory`), you also have the alternative to utilize the `Consul`_ server's storage capabilities.

For further details on managing Ocelot configurations via a Consul instance, please consult the ":ref:`sd-consul-configuration-in-kv`" section.

.. _config-build-from-scratch:

Build From Scratch
------------------

  Class: `FileConfiguration <https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileConfiguration.cs>`_

Storing, reading, and writing static configurations may have limitations.
Therefore, for more flexible and advanced scenarios the ``FileConfiguration`` object can be built from scratch in C# code of Ocelot application startup.
Additionally after reading static configuration from various sources such as, remote file systems, remote storages or cloudages, you can rewrite options to the configuration.

Ocelot does not provide a fluent syntax to build configuration on fly as other products do.
However, it is possible to inject a ``FileConfiguration`` object during Ocelot startup using the :ref:`di-configuration-addocelot-methods` with a special parameter:

.. code-block:: csharp

    public static IConfigurationBuilder AddOcelot(this IConfigurationBuilder builder, FileConfiguration fileConfiguration, /* optional */);

The method above will deserialize the object to disk.
If you prefer to keep the configuration in memory, the following method includes the ``MergeOcelotJson`` parameter:

.. code-block:: csharp

    public static IConfigurationBuilder AddOcelot(this IConfigurationBuilder builder, FileConfiguration fileConfiguration, IWebHostEnvironment env, MergeOcelotJson mergeTo, /* optional */);

In summary, the final .NET 8+ solution should be written in `Program`_ using `top-level statements <https://learn.microsoft.com/en-us/dotnet/csharp/fundamentals/program-structure/top-level-statements>`_:

.. code-block:: csharp
  :emphasize-lines: 8,13,14

    using Ocelot.Configuration.File;
    using Ocelot.DependencyInjection;
    using Ocelot.Middleware;

    var builder = WebApplication.CreateBuilder(args);

    // Build Ocelot's configuration object on the fly:
    var config = new FileConfiguration(); // create new or read static state from anywhere
    // ... initialize or rewrite props: add routes, global config, etc.

    builder.Configuration
        .SetBasePath(builder.Environment.ContentRootPath)
        .AddOcelot(config) // MergeOcelotJson.ToFile : writing config JSON back to disk
        .AddOcelot(config, builder.Environment, MergeOcelotJson.ToMemory); // merging to memory
    builder.Services
        .AddOcelot(builder.Configuration);

    var app = builder.Build();
    await app.UseOcelot();
    await app.RunAsync();

As a final step, you could add shutdown logic to save the complete configuration back to the storage, deserializing it to JSON format.

.. _config-http-handler-options:

``HttpHandlerOptions``
----------------------

  | Class: `FileHttpHandlerOptions <https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/File/FileHttpHandlerOptions.cs>`_
  | MS Learn: `SocketsHttpHandler Class <https://learn.microsoft.com/en-us/dotnet/api/system.net.http.socketshttphandler>`_

Use ``HttpHandlerOptions`` in a route configuration to set up `HttpMessageHandler <https://github.com/search?q=repo%3AThreeMammals%2FOcelot+HttpMessageHandler+path%3A%2F%5Esrc%5C%2F%2F&type=code>`_ behavior
based on a `SocketsHttpHandler <https://github.com/search?q=repo%3AThreeMammals%2FOcelot+SocketsHttpHandler+path%3A%2F%5Esrc%5C%2F%2F&type=code>`_ instance:
These options can be set at the route or global level for both static and :doc:`../features/dynamic-routing`.

.. code-block:: json

  "HttpHandlerOptions": {
    "AllowAutoRedirect": false,
    "MaxConnectionsPerServer": 2147483647, // max integer
    "PooledConnectionLifetimeSeconds": 120,
    "UseCookieContainer": false,
    "UseCredentials": false,
    "UseProxy": false,
    "UseTracing": false
  }

.. list-table::
    :widths: 25 75
    :header-rows: 1

    * - *Option*
      - *Description*
    * - | ``AllowAutoRedirect``
        | default: ``false``
      - This value indicates whether the request should follow `Redirection messages <https://developer.mozilla.org/en-US/docs/Web/HTTP/Status#redirection_messages>`_ (HTTP 3xx status codes).
        Set it ``true`` if the request should automatically follow redirection responses from the downstream resource; otherwise ``false``.
    * - | ``MaxConnectionsPerServer``
        | default: ``2147483647``, maximum integer
      - This controls how many connections the internal ``HttpMessageInvoker`` will open to a single :ref:`hosting-gotchas-iis`/:ref:`hosting-gotchas-kestrel` server.
    * - | ``PooledConnectionLifetimeSeconds``
        | default: ``120`` seconds :sup:`1`
      - This controls how long a connection can be in the pool to be considered reusable. :sup:`1`
    * - | ``UseCookieContainer`` :sup:`2`
        | default: ``false``
      - This indicates whether the handler uses the ``CookieContainer`` property to store server cookies and uses these cookies when sending requests. :sup:`2`
    * - | ``UseCredentials`` :sup:`3`
        | default: ``false``
      - When set to ``true``, Ocelot will configure the downstream ``SocketsHttpHandler`` to use the process's default credentials.
        This enables pass-through of Windows/Integrated credentials to downstream services when supported by the downstream endpoint and the transport.
        Use this option only for trusted/private networks. :sup:`3`
    * - | ``UseProxy``
        | default: ``false``
      - Refer to MS Learn: `UseProxy Property <https://learn.microsoft.com/en-us/dotnet/api/system.net.http.socketshttphandler.useproxy>`_
    * - | ``UseTracing`` :sup:`4`
        | default: ``false``
      - This enables :doc:`../features/tracing` feature in Ocelot. :sup:`4`

.. note::

  1. If the ``PooledConnectionLifetimeSeconds`` option is not defined, the default value is ``120`` seconds,
  which is hardcoded in the `HttpHandlerOptions <https://github.com/ThreeMammals/Ocelot/blob/develop/src/Configuration/HttpHandlerOptions.cs>`_ class as the ``DefaultPooledConnectionLifetimeSeconds`` constant.

  2. If you use the ``CookieContainer``, Ocelot caches the ``HttpMessageInvoker`` for each downstream service.
  This means that all requests to that downstream service will share the same cookies.
  Issue `274 <https://github.com/ThreeMammals/Ocelot/issues/274>`_ was created because a user noticed that the cookies were being shared.
  The Ocelot team tried to think of a nice way to handle this but we think it is impossible.
  If you don't cache the clients, that means each request gets a new client and therefore a new cookie container.
  If you clear the cookies from the cached client container, you get race conditions due to inflight requests. 
  This would also mean that subsequent requests don't use the cookies from the previous response!
  All in all not a great situation.
  We would avoid setting ``UseCookieContainer`` to ``true`` unless you have a really really good reason.
  Just look at your response headers and forward the cookies back with your next request!

  3. The ``UseCredentials`` option affects authentication and authorization of downstream services,
  please also review the ":ref:`Pass Through Authentication <authentication-pass-through>`" and ":ref:`Pass Through Authorization <authorization-pass-through>`" sections for details,
  important warnings and examples on how to use or override credential behavior securely.
  Note, the option is available as of version `26.0`_.
  
  4. ``UseTracing`` option adds a tracing ``DelegatingHandler`` (aka ``Ocelot.Requester.ITracingHandler``) after obtaining it from ``ITracingHandlerFactory``,
  encapsulating the ``Ocelot.Logging.IOcelotTracer`` service of DI-container.

.. note::
  Prior to version `24.1`_, global ``HttpHandlerOptions`` were not accessible, as they were only available at the route level for static routes.
  Since version `24.1`_, global configuration is supported for both static and dynamic routes.

.. _ssl-errors:

SSL Errors
----------

If you want to ignore SSL warnings (errors), set the following in your route configuration:

.. code-block:: json

    "DangerousAcceptAnyServerCertificateValidator": true

**We don't recommend doing this!**
The team suggests creating your own certificate and then getting it trusted by your local (or remote) machine, if you can.
For ``https`` scheme, this fake validator was requested by issue `309 <https://github.com/ThreeMammals/Ocelot/issues/309>`_.
For ``wss`` scheme, this fake validator was added by PR `1377 <https://github.com/ThreeMammals/Ocelot/pull/1377>`_. 

  **Note**: As a team, we do not consider it an ideal solution.
  On one hand, the community wants to have an option to work with self-signed certificates.
  But on the other hand, currently, source code scanners detect two serious security vulnerabilities because of this fake validator in version `20.0`_ and higher.
  The Ocelot team will rethink this unfortunate situation, and it is highly likely that this feature will at least be redesigned or removed completely.

For now, the SSL fake validator makes sense in local development environments when a route has ``https`` or ``wss`` schemes with self-signed certificates for those routes.
There are no other reasons to use the ``DangerousAcceptAnyServerCertificateValidator`` property at all!

As a team, we highly recommend following these instructions when developing your gateway app with Ocelot:

* **Local development environments**: Use this feature to avoid SSL errors for self-signed certificates in the case of ``https`` or ``wss`` schemes.
  We understand that some routes should have the downstream scheme exactly with SSL, because they are also in development and/or deployed using SSL protocols.
  However, we believe that, especially for local development, you can switch from ``https`` to ``http`` without any objection since the services are in development and there is no risk of data leakage.

* **Remote development environments**: Everything is the same as for local development.
  However, this case is less strict; you have more options to use real certificates to switch off the feature.
  For instance, you can deploy downstream services to cloud and hosting providers that have their own signed certificates for SSL.
  At least your team can deploy one remote web server to host downstream services. Install your own certificate or use the cloud provider's one.

* **Staging or testing environments**: We do not recommend using self-signed certificates because web servers should have valid certificates installed.
  Ask your system administrator or DevOps engineers to create valid certificates.

* **Production environments**: **Do not use self-signed certificates at all!**
  System administrators or DevOps engineers must create real valid certificates signed by hosting or cloud providers.
  **Switch off the feature for all routes!**
  Remove the ``DangerousAcceptAnyServerCertificateValidator`` property for all routes in the production version of the `ocelot.json`_ file!

.. _config-http-version:

``DownstreamHttpVersion``
-------------------------

  MS Learn: `HttpVersion Class <https://learn.microsoft.com/en-us/dotnet/api/system.net.httpversion>`_

Ocelot allows you to choose the HTTP version it will use to make the proxy request. It can be set as ``1.0``, ``1.1``, or ``2.0``.

.. _config-version-policy:

``DownstreamHttpVersionPolicy`` [#f3]_
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

  Enum: `HttpVersionPolicy <https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpversionpolicy>`_

This routing property enables the configuration of the ``VersionPolicy`` property within ``HttpRequestMessage`` objects for downstream HTTP requests.
For additional details, refer to the following documentation:

* `HttpRequestMessage.VersionPolicy Property <https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httprequestmessage.versionpolicy>`_
* `HttpVersionPolicy Enum <https://learn.microsoft.com/en-us/dotnet/api/system.net.http.httpversionpolicy>`_
* `HttpVersion Class <https://learn.microsoft.com/en-us/dotnet/api/system.net.httpversion>`_

The ``DownstreamHttpVersionPolicy`` option is intricately linked with the :ref:`config-http-version` setting.
Therefore, merely specifying ``DownstreamHttpVersion`` may sometimes be inadequate, particularly if your downstream services or Ocelot logs report HTTP connection errors such as ``PROTOCOL_ERROR``.
In these routes, selecting the precise ``DownstreamHttpVersionPolicy`` value is crucial for the ``HttpVersion`` policy to prevent such protocol errors.

HTTP2 version policy
^^^^^^^^^^^^^^^^^^^^

**Given** you aim to ensure a smooth HTTP/2 connection setup for the Ocelot app and downstream services with SSL enabled:

.. code-block:: json

  {
    "DownstreamScheme": "https",
    "DownstreamHttpVersion": "2.0",
    "DownstreamHttpVersionPolicy": "", // empty or not defined
    "DangerousAcceptAnyServerCertificateValidator": true
  }

**And** you configure global settings to use :ref:`hosting-gotchas-kestrel` with this snippet:

.. code-block:: csharp

    var builder = WebApplication.CreateBuilder(args);
    builder.WebHost.ConfigureKestrel(serverOptions =>
    {
        serverOptions.ConfigureEndpointDefaults(listenOptions =>
        {
            listenOptions.Protocols = HttpProtocols.Http2;
        });
    });

**When** all components are set to communicate exclusively via HTTP/2 without TLS (plain HTTP).

**Then** the downstream services may display error messages such as:

.. code-block::

  HTTP/2 connection error (PROTOCOL_ERROR): Invalid HTTP/2 connection preface

To resolve the issue, ensure that ``HttpRequestMessage`` has its ``VersionPolicy`` set to ``RequestVersionOrHigher``.
Therefore, the ``DownstreamHttpVersionPolicy`` should be defined as follows:

.. code-block:: json

  {
    "DownstreamHttpVersion": "2.0",
    "DownstreamHttpVersionPolicy": "RequestVersionOrHigher" // !
  }

Dependency Injection
--------------------

  Class: `ConfigurationBuilderExtensions`_

*Dependency Injection* for this *Configuration* feature in Ocelot is designed to extend and/or control the configuration of the Ocelot Core before the stage of building ASP.NET Core pipeline services.
The primary methods are :ref:`di-configuration-addocelot-methods` within the ``ConfigurationBuilderExtensions`` class, which offers several overloaded versions with corresponding signatures.
You can utilize these methods in the `Program`_.cs file of your gateway app to configure the Ocelot pipeline and services.

Find additional details in the dedicated :ref:`di-configuration-overview` section and in subsequent sections related to the :doc:`../features/dependencyinjection` chapter.

.. _config-custom-properties:

Extend with Custom Properties [#f6]_
-------------------------------------

  **Sample**: `Ocelot.Samples.Configuration`_

Ocelot does not restrict any ``ocelot.*.json`` configuration file to the well-known :ref:`config-route-schema`, :ref:`config-dynamic-route-schema`, :ref:`config-aggregate-route-schema` or :ref:`config-global-configuration-schema` properties and options.
You are free to add your own, arbitrary, non-schema JSON properties (options) at the route or ``GlobalConfiguration`` level, next to the standard ones, without declaring them anywhere in advance.

As explained in the :ref:`Merging Files <config-merging-files>` section, when several ``ocelot.*.json`` files are merged together, their sections (``Routes``, ``DynamicRoutes``, ``Aggregates``, ``GlobalConfiguration``) are merged by Newtonsoft's ``JToken`` merge functionality rather than one file simply overwriting another.
This means custom properties (options) declared in different files, for example environment-specific defaults kept in ``ocelot.global.json`` and route-specific overrides kept in a dedicated ``ocelot.{name}.json`` file, are combined into a single object rather than lost during merging.

Defining custom properties/options
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

Custom properties can be simple values, arrays, or nested objects. They live alongside the well-known schema properties and options:

.. code-block:: json
  :emphasize-lines: 6-7, 12-17

  {
    "Routes": [
      {
        "UpstreamPathTemplate": "/weather/current/{city}",
        // other route properties...
        "DefaultCity": "Paris", // custom property
        "DefaultCountry": "France" // custom property
      }
    ],
    "GlobalConfiguration": {
      // other global properties...
      "DefaultCountry": "England", // custom property
      "DefaultCities": [ "Dublin", "London", "Edinburgh" ], // custom array
      "Defaults": { // custom options object
        "Country": "UK",
        "City": "London",
        "HighTemp": 30
      }
    }
  }

Reading custom properties via ``IConfiguration``
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

The `ConfigurationExtensions`_ class adds several ``Ocelot*`` helper methods to the ``IConfiguration`` interface, so custom properties can be read directly from the merged configuration without defining your own C# model for them:

.. code-block:: csharp
  :emphasize-lines: 3,4,7,8

  var configuration = builder.Configuration;
  static string GlobalPath(string name) => $"{nameof(FileConfiguration.GlobalConfiguration)}:{name}";
  string defaultCountry = configuration[GlobalPath("DefaultCountry")]; // raw indexer, custom property
  defaultCountry = configuration.OcelotGlobalProperty<string>("DefaultCountry"); // typed helper, custom property

  string[] defaultCities = configuration.OcelotGlobalSection("DefaultCities").Get<string[]>(); // custom array
  defaultCities = configuration.OcelotGlobalProperty<string[]>("DefaultCities"); // custom array

  DefaultInfo defaults = configuration.OcelotGlobalProperty<DefaultInfo>("Defaults"); // custom options object

The same helpers work at the route level, falling back to the ``GlobalConfiguration`` value when the route itself has no custom property (option) defined:

.. code-block:: csharp
  :emphasize-lines: 2,3

  var routeWeather = configuration.OcelotRoute("/weather/current/{city}"); // by UpstreamPathTemplate
  var weatherDefaultCity = configuration.OcelotProperty<string>("DefaultCity", routeWeather); // route-level custom property
  var weatherDefaultCountry = configuration.OcelotProperty<string>("DefaultCountry", routeWeather); // falls back to global if not set on the route

Reading custom properties via Newtonsoft's ``JObject``/``JToken``
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

If you prefer working with the raw merged JSON, the `ConfigurationBuilderExtensions`_ class adds the equivalent ``OcelotJ*`` helper methods to the ``IConfigurationBuilder`` interface:

.. code-block:: csharp
  :emphasize-lines: 1,2,3

  JObject jGlobal = configuration.OcelotJGlobalConfiguration();
  string defaultCountry = configuration.OcelotJGlobalProperty<string>("DefaultCountry"); // custom property
  string[] defaultCities = configuration.OcelotJGlobalProperty<string[]>("DefaultCities"); // custom array
  DefaultInfo defaults = configuration.OcelotJGlobalProperty<DefaultInfo>("Defaults"); // custom options object

  JObject jWeather = configuration.OcelotJRoute("/weather/current/{city}"); // case insensitive by default
  string weatherDefaultCity = jWeather["DefaultCity"].Value<string>(); // custom property via JToken indexer
  weatherDefaultCity = configuration.OcelotJProperty<string>("DefaultCity", "/weather/current/{city}"); // search route + get property + cast value

Detecting custom properties not defined in the schema
^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^^

Sometimes you need to discover which properties of a route or of the ``GlobalConfiguration`` section are *not* part of the Ocelot schema, for example to log them, validate them, or feed them into your own extension.
The `Ocelot.Samples.Configuration`_ sample app demonstrates a small reusable helper for this purpose, based on reflection over the corresponding ``File*`` model class:

.. code-block:: csharp

  public static List<JProperty> OcelotCustomProperties<TFileModel>(this JObject jsonObject)
  {
      var schemaProperties = typeof(TFileModel)
          .GetProperties(BindingFlags.Public | BindingFlags.Instance)
          .Select(p => p.Name)
          .ToHashSet();

      return jsonObject.Properties()
          .Where(p => !schemaProperties.Contains(p.Name))
          .ToList();
  }

Given a ``JObject`` obtained through one of the ``OcelotJ*`` helpers described above, custom properties can now be enumerated as follows:

.. code-block:: csharp
  :emphasize-lines: 2,6

  JObject jRoute = configuration.OcelotJRoute("/weather/current/{city}");
  List<JProperty> routeCustomProps = jRoute.OcelotCustomProperties<FileRoute>();

  JObject jGlobal = configuration.OcelotJGlobalConfiguration();
  List<JProperty> globalCustomProps = jGlobal.OcelotCustomProperties<FileGlobalConfiguration>();
  foreach (JProperty jp in globalCustomProps)
      Console.WriteLine($"{jp.Name} -> {jp.Value}");

See the :ref:`config-sample` section for the complete walkthrough of this recipe against the sample app's `ocelot-configuration <https://github.com/ThreeMammals/Ocelot/tree/develop/samples/Configuration/ocelot-configuration>`_ files.

.. _config-route-metadata:

Extend with ``Metadata``
------------------------

  Feature: :doc:`../features/metadata` [#f4]_

The ``Metadata`` options can store any arbitrary data that users can access in middlewares, delegating handlers, etc.
By using the *metadata*, users can implement their own logic and extend the functionality of Ocelot.

The :doc:`../features/metadata` feature is designed to extend both the static :ref:`config-route-schema` and :ref:`config-dynamic-route-schema`.
Global *metadata* must be defined in the ``Metadata`` section, while parsing options should be placed in the ``MetadataOptions`` section.

The following example demonstrates practical usage of this feature:

.. code-block:: json
  :emphasize-lines: 10,21-22

  {
    "Routes": [
      {
        // other opts...
        "Metadata": {
          "api-id": "FindPost",
          "my-extension/param1": "overwritten-value",
          "other-extension/param1": "value1",
          "other-extension/param2": "value2",
          "tags": "tag1, tag2, area1, area2, func1",
          "json": "[1, 2, 3, 4, 5]"
        }
      }
    ],
    "GlobalConfiguration": {
      // other opts...
      "Metadata": {
        "instance_name": "dc-1-54abcz",
        "my-extension/param1": "default-value"
      },
      "MetadataOptions": {
        // parsing metadata opts...
      }
    }
  }

.. _break3: http://break.do

  **Note**: Route *metadata* prevails over global *metadata* from the ``GlobalConfiguration`` section.
  Therefore, if the same key data are defined both at the route and global levels, the route *metadata* overrides the global ones.

Now, the route *metadata* can be accessed through the `DownstreamRoute <https://github.com/search?q=repo%3AThreeMammals%2FOcelot+DownstreamRoute%28%29&type=code>`_ object:

.. code-block:: csharp
  :emphasize-lines: 8,9

  using Ocelot.Metadata;

  public static class OcelotMiddlewares
  {
      public static Task PreAuthenticationMiddleware(HttpContext context, Func<Task> next)
      {
          var route = context.Items.DownstreamRoute();
          var param1 = route.GetMetadata<string>("my-extension/param1") ?? throw new ArgumentNullException("my-extension/param1");
          var param2 = route.GetMetadata<string>("other-extension/param2", "default-value");
          // Working with metadata...
          return next();
      }
  }

For comprehensive documentation, please refer to the :doc:`../features/metadata` chapter.

.. _config-timeout:

``Timeout``
-----------

This feature [#f5]_ is designed as part of the ``MessageInvokerPool``, which contains cached ``HttpMessageInvoker`` objects per route.
Each created ``HttpMessageInvoker`` encapsulates an ``HttpMessageHandler``, specifically a ``SocketsHttpHandler`` instance, which serves as the base handler for the request pipeline.
This pipeline also includes all user-defined :doc:`../features/delegatinghandlers`.
Finally, both the :doc:`../features/delegatinghandlers` and the base ``SocketsHttpHandler`` are wrapped by Ocelot's custom ``TimeoutDelegatingHandler``, which provides the internal timeout functionality.

  **Note**: This design is subject to future review because ``TimeoutDelegatingHandler`` overrides/mimics the default timeout properties of ``SocketsHttpHandler``, as well as the behavior of ``HttpMessageInvoker`` as a controller for ``HttpMessageHandler`` objects.

To configure timeouts (in seconds) at different levels, choose the appropriate level and provide the corresponding JSON configuration.

Route timeout
^^^^^^^^^^^^^

A *route timeout* (also known as Requester middleware timeout based on ``TimeoutDelegatingHandler``) can be easily defined using the following JSON, according to the :ref:`config-route-schema`:

.. code-block:: json

  {
    // upstream props
    // downstream props
    "Timeout": 3 // seconds
  }

Please note that the route-level timeout takes precedence over the global timeout.
The same configuration applies to *dynamic routes*, according to the :ref:`config-dynamic-route-schema`.

Global timeout
^^^^^^^^^^^^^^

A *global configuration timeout* can be defined using the following JSON, according to the :ref:`config-global-configuration-schema`:

.. code-block:: json

  {
    // routes...
    "GlobalConfiguration": {
      // other props
      "Timeout": 60 // seconds, 1 minute
    }
  }

Please note that the global timeout is substituted into a route if the route-level timeout is not defined, and it takes precedence over the absolute :ref:`config-default-timeout`.
Additionally, the global timeout may be omitted in the JSON configuration in favor of the absolute :ref:`config-default-timeout`, which is also configurable via a property of the C# static class.

QoS timeout
^^^^^^^^^^^

A :doc:`../features/qualityofservice` (QoS) *timeout* can be defined using the :ref:`qos-schema` and the QoS :ref:`qos-timeout-strategy`:

.. code-block:: json

  "QoSOptions": {
    "Timeout": 5000 // milliseconds
  }

Please note, the *Quality of Service* timeout takes precedence over both route-level and global timeouts, which are ignored when QoS is enabled.
Additionally, avoid defining both *timeouts* in the same route, as the QoS timeout has higher priority than the route-level timeout.
Therefore, the following route configuration **is not** recommended:

.. code-block:: json

  {
    // route props...
    "Timeout": 3, // seconds
    "QoSOptions": {
      "Timeout": 5000 // milliseconds
    }
  }

So, route ``Timeout`` will be ignored in favor of QoS ``Timeout``.
Moreover, because the 3-second duration is shorter than 5000 milliseconds, you may observe warning messages in the logs that begin with the following sentence:

.. code-block:: text

  Route '/xxx' has Quality of Service settings (QoSOptions) enabled, but either the route Timeout or the QoS Timeout is misconfigured: ...

For more details about this warning, refer to the :ref:`qos-notes-qos-and-route-global-timeouts` note in the :doc:`../features/qualityofservice` chapter.
Your next recommended action is to completely remove the 3-second ``Timeout`` property or comment it out:

.. code-block:: json

  {
    // "Timeout": 3, // seconds
    "QoSOptions": {
      "Timeout": 5000 // milliseconds
    }
  }

.. note::

  1. Both route ``Timeout`` and QoS ``Timeout`` are nullable positive integers, with a minimum valid value of ``1``.
  Values in the range ``(-∞, 0]`` are treated as "no value" and will be automatically converted to the absolute :ref:`config-default-timeout`, effectively ignoring the property.

  2. The unit of measurement for route ``Timeout`` is seconds,
  whereas QoS ``Timeout`` is measured in milliseconds.

.. _config-default-timeout:

Default timeout
^^^^^^^^^^^^^^^
.. _DefTimeout: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22const+int+DefTimeout%22&type=code
.. _DefaultTimeoutSeconds: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22static+int+DefaultTimeoutSeconds%22&type=code

Timeout values defined at different levels in the JSON configuration can serve as fallback defaults for other levels.

- The absolute timeout (also known as ``DownstreamRoute`` `DefaultTimeoutSeconds`_) defaults to 90 seconds (as defined by the ``DownstreamRoute`` `DefTimeout`_ constant).
  It acts as the default timeout when neither route-level nor global timeouts are defined.
- The global configuration timeout, if not defined, also defaults to ``DownstreamRoute.DefaultTimeoutSeconds``.
  If defined, it serves as the default timeout for all routes.
- The Quality of Service (QoS) global timeout acts as the default timeout for all routes where QoS is enabled.

To configure the absolute timeout (currently 90 seconds, as defined by the ``DownstreamRoute`` `DefTimeout`_ constant),
assign the desired number of seconds to the ``DownstreamRoute`` `DefaultTimeoutSeconds`_ static property in your `Program`_ class:

.. code-block:: csharp

  using Ocelot.Configuration;

  DownstreamRoute.DefaultTimeoutSeconds = 3; // seconds, value must be >= 3

However, keep in mind that the absolute timeout has the lowest priority—therefore, route-level and global timeouts will override this C# property if they are defined.

.. _config-downstream-hosts:

``DownstreamHosts``
-------------------

This feature [#f7]_ allows you to define a downstream host once, in the ``GlobalConfiguration`` section, and to refer to it from many routes by its name, which is called an *alias*.
It is useful when several routes forward requests to the same service, and when the address of that service is different in each environment.

.. code-block:: json
  :emphasize-lines: 8, 14

  {
    "Routes": [
      {
        "UpstreamPathTemplate": "/orders/{everything}",
        "DownstreamPathTemplate": "/api/orders/{everything}",
        "DownstreamScheme": "http",
        "DownstreamHostAndPorts": [
          { "Host": "{OrderService}" }
        ]
      }
    ],
    "GlobalConfiguration": {
      "DownstreamHosts": {
        "OrderService": { "Host": "localhost", "Port": 5005 }
      }
    }
  }

The ``DownstreamHosts`` option is a dictionary: the key is the name of the alias, and the value has the same ``Host`` and ``Port`` properties as an item of the ``DownstreamHostAndPorts`` route option.
To refer to an alias, write its name in braces as the whole ``Host`` value of the route.
Ocelot replaces the reference with the host of the alias when it builds the routes, so the configuration file itself is never changed.

The following rules apply:

* The name of an alias is not case-sensitive, so ``{OrderService}`` and ``{orderservice}`` refer to the same alias.
* The reference must be the whole ``Host`` value.
  A value such as ``{OrderService}.internal`` is not a reference, and it is not a valid host either, so Ocelot does not start with it, as explained below.
* If the ``Port`` of the route is greater than zero, it is used instead of the ``Port`` of the alias.
  If both ports are zero, Ocelot does not set the port, and the downstream request keeps the port of the upstream request.
  It is the same for a usual host without the ``Port``, so define the ``Port`` of the alias or of the route.
* An alias has no scheme: it is defined by the ``DownstreamScheme`` option of the route.
* Aliases and usual hosts can be mixed in the ``DownstreamHostAndPorts`` option of a route, and :doc:`../features/loadbalancer` works with the hosts of the aliases.
* Aliases are available only for static routes.
  If a route has the ``ServiceName`` option, its ``DownstreamHostAndPorts`` option is ignored by :doc:`../features/servicediscovery`, and so are the aliases in it.

Ocelot validates the aliases when the configuration is loaded, and it does not start if one of the following is true:

* A route refers to an alias that is not defined, or the reference has no name, such as ``{}``.
  The error message contains the names of all defined aliases.
* The ``Host`` of a route contains braces, but it is not a reference.
  For example, it is ``{OrderService}.internal``, or it is a reference with a space before or after it.
* An alias has no ``Host``, or its definition is not an object with the ``Host`` and ``Port`` properties.
* The ``Host`` of an alias is neither a host name nor an IP address.
  For example, it is a URL with a scheme, it contains a port or a path, or it refers to another alias.
* The ``Port`` of an alias is not between 0 and 65535.
* The names of two aliases differ only by case.

The hosts of routes, which are the first two items, are checked only if at least one alias is defined.

For example, Ocelot fails to start with the following error if a route refers to the ``{OrderServcie}`` alias, which has a typo in its name:

.. code-block:: text

  Unable to start Ocelot, errors are:
  FileValidationFailedError: Route '/orders/{everything}' has undefined downstream host aliases: {OrderServcie}! Aliases defined in GlobalConfiguration.DownstreamHosts: OrderService.

If the ``DownstreamHosts`` option is empty or absent, the hosts of routes are validated as in the versions without aliases.
So a ``Host`` value with braces does not stop Ocelot from starting: it is used as written, and Ocelot logs a warning.
Check the log for this warning if the requests to a route with an alias fail.

To change the host of an alias for an environment, override it in the environment file, as described in the :ref:`config-multiple-environments` section.
For example, the following ``ocelot.Production.json`` file changes the host of the alias, and the ``Port`` is still read from the primary ``ocelot.json`` file:

.. code-block:: json

  {
    "GlobalConfiguration": {
      "DownstreamHosts": {
        "OrderService": { "Host": "orders.internal" }
      }
    }
  }

The same is possible with any other configuration provider that is added to the configuration builder after the Ocelot files.
For example, call the ``AddEnvironmentVariables()`` method after them, and set the ``GlobalConfiguration__DownstreamHosts__OrderService__Host`` environment variable.

  **Note 1**: The ``DownstreamHosts`` option must be a JSON object, not an array, and the name of an alias cannot contain a colon, because the colon separates the keys of ASP.NET Core configuration.

  **Note 2**: If you use the :ref:`config-merging-files` feature, define the aliases in the ``ocelot.global.json`` file, because the ``GlobalConfiguration`` section of other files is not merged.
  Aliases defined in other files are lost, and if no alias is left, the routes are not checked, as explained above.

  **Note 3**: When the host of an alias is changed and the configuration is reloaded, as described in the :ref:`config-reload-on-change` section, the routes send requests to the new host.
  The exception is a route with the :ref:`lb-cookiestickysessions-balancer`: its load balancer is found by the ``Key`` of the session cookie only, so it uses the old hosts until Ocelot is restarted.
  This is the same for aliases and for usual hosts.

.. _config-sample:

Sample
------

  Sample: `Ocelot.Samples.Configuration`_

The `Ocelot.Samples.Configuration`_ app is dedicated to demonstrating the :doc:`../features/configuration` feature end-to-end: merging several ``ocelot.*.json`` files (see :ref:`Merging Files <config-merging-files>`),
and then reading both well-known and custom, non-schema properties (see :ref:`Extend with Custom Properties <config-custom-properties>`) from the resulting configuration by using the new Dependency Injection helpers described in this chapter.

The sample's `ocelot-configuration <https://github.com/ThreeMammals/Ocelot/tree/develop/samples/Configuration/ocelot-configuration>`_ folder contains the following files, which are merged together at startup as explained in the :ref:`Merging Files <config-merging-files>` section:

* ``ocelot.global.json`` defines the ``GlobalConfiguration`` section, including custom properties ``DefaultCountry``, ``DefaultCities`` (a custom array), and ``Defaults`` (a custom options object).
* ``ocelot.weather.json`` defines a ``/weather/current/{city}`` route with route-level custom properties ``DefaultCity`` and ``DefaultCountry``.
* ``ocelot.posts.json`` defines a ``/ocelot/posts/{id}`` route, keyed as ``R3``, with no custom properties of its own.
* ``ocelot.docs.json`` defines a ``/ocelot/docs/{everything}`` route.

The `Program`_.cs file wires up the merging feature first:

.. code-block:: csharp
  :emphasize-lines: 3

  builder.Configuration
      .SetBasePath(builder.Environment.ContentRootPath)
      .AddOcelot("ocelot-configuration", builder.Environment); // multiple environment files (ocelot.*.json) to be merged to ocelot.json file and write it back to disk
      //.AddOcelot("ocelot-configuration", builder.Environment, MergeOcelotJson.ToMemory); // to be merged to ocelot.json JSON-data and keep it in memory

Then it showcases the new helpers from the `ConfigurationExtensions`_ and `ConfigurationBuilderExtensions`_ classes to read both well-known sections and the ``DefaultCountry``, ``DefaultCities`` and ``Defaults`` custom properties:

.. code-block:: csharp

  var configuration = builder.Configuration;
  var ocRoot = configuration.OcelotRoot();
  var ocRoutes = configuration.OcelotRoutes();
  var ocGlobal = configuration.OcelotGlobalConfiguration();
  var ocBaseUrl = configuration.OcelotGlobalSection(nameof(FileGlobalConfiguration.BaseUrl));
  var baseUrl = configuration.OcelotGlobalProperty<string>(nameof(FileGlobalConfiguration.BaseUrl));

  // Custom properties, custom arrays and custom options classes (e.g. DefaultInfo) of the GlobalConfiguration section
  string defaultCountry = configuration.OcelotGlobalProperty<string>("DefaultCountry");
  string[] defaultCities = configuration.OcelotGlobalProperty<string[]>("DefaultCities");
  DefaultInfo defaults = configuration.OcelotGlobalProperty<DefaultInfo>("Defaults");

  // Route-level custom properties, with fallback to global values
  var routeWeather = configuration.OcelotRoute("/weather/current/{city}");
  var weatherDefaultCity = configuration.OcelotProperty<string>("DefaultCity", routeWeather);
  var weatherDefaultCountry = configuration.OcelotProperty<string>("DefaultCountry", routeWeather);

  var routePosts = configuration.OcelotRoute(key: "R3");
  var postsDefaultCountry = configuration.OcelotProperty<string>("DefaultCountry", routePosts); // no route-level property, reads from global

Finally, the sample also demonstrates the equivalent ``OcelotJ*`` helpers based on Newtonsoft's ``JObject``/``JToken``, together with a sample-local ``OcelotCustomProperties<TFileModel>()`` extension method (declared in the sample's ``Helpers.cs`` file) that detects custom properties of a route or of the ``GlobalConfiguration`` section by comparing them against the corresponding ``File*`` schema class:

.. code-block:: csharp

  string otJson = configuration.OcelotJson(); // JSON of merged ocelot.json file
  JObject jRoot = configuration.OcelotJObject(); // JObject.Parse(otJson)
  JArray jRoutes = configuration.OcelotJRoutes();
  JObject jGlobal = configuration.OcelotJGlobalConfiguration();

  foreach (JToken jRt in jRoutes)
  {
      var jRoute = jRt as JObject;
      var customProps = jRoute.OcelotCustomProperties<FileRoute>();
      // ... log or process customProps ...
  }

  var customGlobal = jGlobal.OcelotCustomProperties<FileGlobalConfiguration>();
  // ... log or process customGlobal ...

Run the sample and observe the console output: it prints the detected routes and then, for every route and for the ``GlobalConfiguration`` section, lists any custom properties and options that are not part of the Ocelot JSON schema.
Refer to the :ref:`config-merging-recipes` and :ref:`Extend with Custom Properties <config-custom-properties>` sections above for a detailed explanation of every helper method used in this sample.

""""

.. [#f1] The ":ref:`Merging Files <config-merging-files>`" feature was requested in issue `296`_, since then we extended it in issue `1216`_ (PR `1227`_) as ":ref:`Merging files to memory <config-merging-tomemory>`" subfeature which was released as a part of version `23.2`_.
.. [#f2] The ":ref:`Merging files to memory <config-merging-tomemory>`" feature is based on the `MergeOcelotJson <https://github.com/ThreeMammals/Ocelot/blob/develop/src/DependencyInjection/MergeOcelotJson.cs>`_ enumeration type with values: ``ToFile`` and ``ToMemory``. The 1st one is implicit by default, and the second one is exactly what you need when merging to memory. See more details on implementations in the `ConfigurationBuilderExtensions`_ class.
.. [#f3] The ":ref:`DownstreamHttpVersionPolicy <config-version-policy>`" feature was requested in issue `1672`_ as a part of version `23.3`_.
.. [#f4] The ":ref:`config-route-metadata`" feature was requested in issues `738`_ and `1990`_, and it was released as part of version `23.3`_.
.. [#f5] The initial draft design of the :ref:`config-timeout` feature was implemented in pull request `1824`_ as ``TimeoutDelegatingHandler`` (released in version `23.0`_), but this version supported only the built-in `default timeout of 90 seconds <https://github.com/ThreeMammals/Ocelot/blob/24.0.0/src/Ocelot/Requester/MessageInvokerPool.cs#L38>`_.
  The full :ref:`config-timeout` feature was requested in issue `1314`_, implemented in pull request `2073`_, and officially released as part of version `24.1`_.
.. [#f6] The ":ref:`Extend with Custom Properties <config-custom-properties>`" feature, including the merging of custom, non-schema JSON properties described in the :ref:`config-merging-recipes` subsection, was requested in issue `651`_, implemented in pull request `1183`_, and released as part of version `25.0`_.
.. [#f7] The ":ref:`DownstreamHosts <config-downstream-hosts>`" feature was requested in issue `692`_, and it is available starting with version `26.0`_.

.. _296: https://github.com/ThreeMammals/Ocelot/issues/296
.. _585: https://github.com/ThreeMammals/Ocelot/issues/585
.. _651: https://github.com/ThreeMammals/Ocelot/issues/651
.. _692: https://github.com/ThreeMammals/Ocelot/issues/692
.. _738: https://github.com/ThreeMammals/Ocelot/issues/738
.. _1183: https://github.com/ThreeMammals/Ocelot/pull/1183
.. _1216: https://github.com/ThreeMammals/Ocelot/issues/1216
.. _1227: https://github.com/ThreeMammals/Ocelot/pull/1227
.. _1314: https://github.com/ThreeMammals/Ocelot/issues/1314
.. _1672: https://github.com/ThreeMammals/Ocelot/issues/1672
.. _1824: https://github.com/ThreeMammals/Ocelot/pull/1824
.. _1990: https://github.com/ThreeMammals/Ocelot/issues/1990
.. _2073: https://github.com/ThreeMammals/Ocelot/pull/2073

.. _20.0: https://github.com/ThreeMammals/Ocelot/releases/tag/20.0.0
.. _23.0: https://github.com/ThreeMammals/Ocelot/releases/tag/23.0.0
.. _23.2: https://github.com/ThreeMammals/Ocelot/releases/tag/23.2.0
.. _23.3: https://github.com/ThreeMammals/Ocelot/releases/tag/23.3.0
.. _24.1: https://github.com/ThreeMammals/Ocelot/releases/tag/24.1.0
.. _25.0: https://github.com/ThreeMammals/Ocelot/releases/tag/25.0.0
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
