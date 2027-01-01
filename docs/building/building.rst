.. role:: htm(raw)
  :format: html
.. role:: pdf(raw)
  :format: latex pdflatex
.. _Ocelot: https://github.com/ThreeMammals/Ocelot
.. _Cake: https://cakebuild.net
.. _Bash: https://www.gnu.org/software/bash
.. _build.cake: https://github.com/ThreeMammals/Ocelot/blob/main/build.cake
.. _GitHub Actions: https://docs.github.com/en/actions
.. _NuGet: https://www.nuget.org/profiles/ThreeMammals

Building
========
.. contents:: Table of Contents
   :depth: 2
   :local:

This document summarises the build and release process for the `Ocelot`_ project.
The build scripts are written using `Cake`_ (C# Make), with relevant build tasks defined in the '`build.cake`_' file located in the root of the `Ocelot`_ project.
The scripts are designed to be run by developers locally in a `Bash`_ terminal (on any OS), in Command Prompt (CMD) or PowerShell consoles (on Windows OS),
or by a CI/CD server (currently `GitHub Actions`_), with minimal logic defined in the build server itself.

The final goal of the build process is to create ``Ocelot.*`` `NuGet`_ packages (.nupkg files) for redistribution via the `NuGet`_ repository or manually.
The build process consists of several steps: (1) compilation, (2) testing, (3) creating and publishing `NuGet`_ packages, and (4) making an official GitHub release.
The build process requires pre-installed .NET SDKs on the build machine (host) for all target framework monikers: TFMs are ``net10.0`` and ``net11.0`` currently.
In general, the build process is the same across all environments and tools, with a few differences described below.

.. _b-in-ide:

In IDE
------
.. _Release configuration: https://learn.microsoft.com/en-us/visualstudio/debugger/how-to-set-debug-and-release-configurations?view=vs-2022

In an IDE, a DevOps engineer can build the project in Visual Studio IDE or another IDE in `Release configuration`_ mode, but the latest .NET 10/11 SDKs must be pre-installed on the local machine.
However, this approach is not practical because the generated '.nupkg' files must be uploaded to `NuGet`_ manually, and the GitHub release must also be created manually.
A better approach is to utilize the '`build.cake`_' script :ref:`b-in-terminal`, which covers all building scenarios.

.. _b-in-terminal:

In terminal
-----------
.. _./: https://github.com/ThreeMammals/Ocelot/tree/main/

  Folder: `./`_

These are local machine or remote server building scenarios using build scripts, aka '`build.cake`_'.
In these scenarios, the following two commands should be run in a terminal from the project's root folder:

.. code-block:: shell

  dotnet tool restore && dotnet cake  # In Bash terminal
  dotnet tool restore; dotnet cake  # In PowerShell terminal

.. _break: http://break.do

  **Note**: The default target task ("Default") is "Build", and output files will be stored in the ``./artifacts`` directory.

To run a desired target task, you need to specify its *name*:

.. code-block:: shell

  dotnet tool restore && dotnet cake --target=name  # In Bash terminal
  dotnet tool restore; dotnet cake --target=name  # In PowerShell terminal

For example,

- .. code-block:: shell

    dotnet cake --target=Build

  It runs a local build, performing compilation and testing only.

- .. code-block:: shell

    dotnet cake --target=Version
  
  It checks the next version to be tagged in the Git repository during the next release, without performing compilation or testing tasks.

- .. code-block:: shell

    dotnet cake --target=CreateReleaseNotes
  
  It generates Release Notes artifacts in the ``/artifacts/Packages`` folder using the ``ReleaseNotes.md`` template file.

- .. code-block:: shell

    dotnet cake --target=Release

  It creates a release, consisting of the following steps: compilation, testing, generating release notes, creating .nupkg files, publishing `NuGet`_ packages, and finally, making a GitHub release.

.. _dotnet-tools.json: https://github.com/ThreeMammals/Ocelot/blob/main/.config/dotnet-tools.json

  **Note 1**: The building tools for the ``dotnet tool restore`` command are configured in the `dotnet-tools.json`_ file.

  **Note 2**: Some targets (build tasks) require appropriate environment variables to be defined directly in the terminal session (aka secret tokens).

.. _b-with-docker:

With Docker
-----------
.. _docker: https://github.com/ThreeMammals/Ocelot/tree/main/docker
.. _Dockerfile.build: https://github.com/ThreeMammals/Ocelot/blob/main/docker/Dockerfile.build
.. _24.0: https://github.com/ThreeMammals/Ocelot/releases/tag/24.0.0

  Folder: ./`docker`_

The best way to replicate the CI/CD process and build `Ocelot`_ locally is by using the `Dockerfile.build`_ file, which can be found in the '`docker`_' folder in the `Ocelot`_ root directory.
For example, use the following command:

.. code-block:: shell

  docker build --platform linux/amd64 -f ./docker/Dockerfile.build .

You may need to adjust the platform flag depending on your system.

  **Note**: This approach is somewhat excessive, but it will work if you are a masterful Docker user.
  The Ocelot team has not followed this approach since version `24.0`_, favoring :ref:`b-with-ci-cd`-based builds and occasionally building :ref:`b-in-terminal` instead.

.. _b-with-ci-cd:

With CI/CD
----------
.. _workflows: https://github.com/ThreeMammals/Ocelot/tree/main/.github/workflows 
.. _PR: https://github.com/ThreeMammals/Ocelot/actions/workflows/pr.yml
.. _Develop: https://github.com/ThreeMammals/Ocelot/actions/workflows/develop.yml
.. _Release: https://github.com/ThreeMammals/Ocelot/actions/workflows/release.yml
.. _Coveralls: https://coveralls.io
.. |ReleaseButton| image:: https://github.com/ThreeMammals/Ocelot/actions/workflows/release.yml/badge.svg
  :target: https://github.com/ThreeMammals/Ocelot/actions/workflows/release.yml
  :alt: Release Status
  :class: img-valign-textbottom
.. |DevelopButton| image:: https://github.com/ThreeMammals/Ocelot/actions/workflows/develop.yml/badge.svg
  :target: https://github.com/ThreeMammals/Ocelot/actions/workflows/develop.yml
  :alt: Development Status
  :class: img-valign-textbottom
.. |DevelopCoveralls| image:: https://coveralls.io/repos/github/ThreeMammals/Ocelot/badge.svg?branch=develop
  :target: https://coveralls.io/github/ThreeMammals/Ocelot?branch=develop
  :alt: Coveralls Status
  :class: img-valign-textbottom
.. |ReleaseCoveralls| image:: https://coveralls.io/repos/github/ThreeMammals/Ocelot/badge.svg?branch=main
  :target: https://coveralls.io/github/ThreeMammals/Ocelot?branch=main
  :alt: Coveralls Status
  :class: img-valign-textbottom
.. _break2: http://break.do

  | Folder: ./.github/`workflows`_
  | Provider: `GitHub Actions`_
  | Workflows: `PR`_, `Develop`_, `Release`_
  | Dashboard: `Workflow runs <https://github.com/ThreeMammals/Ocelot/actions>`_ (Actions tab)

The `Ocelot`_ project utilizes `GitHub Actions`_ as a CI/CD provider, offering seamless integrations with the GitHub ecosystem and APIs.
Starting from version `24.0`_, all pull requests, development commits, and releases are built using `GitHub Actions`_ workflows.
There are three `workflows`_: one for pull requests (`PR`_), one for the ``develop`` branch (`Develop`_), and one for the ``main`` branch (`Release`_).

  **Note**: Each workflow has a dedicated status badge in the `Ocelot README`_:
  the |ReleaseButton|:pdf:`\href{https://github.com/ThreeMammals/Ocelot/actions/workflows/release.yml}{Release}` button and
  the |DevelopButton|:pdf:`\href{https://github.com/ThreeMammals/Ocelot/actions/workflows/develop.yml}{Develop}` button,
  with the `PR`_ status being published directly in a pull request under the "Checks" tab.

The `PR`_ workflow will track code coverage using `Coveralls`_.
After opening a pull request or submitting a new commit to a pull request, `Coveralls`_ will publish a short message with the current code coverage once the top commit is built.
Considering that `Coveralls`_ retains the entire history but does not fail the build if coverage falls below the threshold, all workflows have a built-in 80% threshold,
applied internally within the ``build-cake`` job, particularly during the "`Cake Build`_" step-action.
If the code coverage of a newly opened pull request drops below the 80% threshold, the `'build-cake' job`_ will fail, logging an appropriate message in the "`Cake Build`_" step.

  **Note 1**: There are special code coverage badges in `Ocelot README`_: the `Develop`_ |DevelopCoveralls| button and the `Release`_ |ReleaseCoveralls| button.

  **Note 2**: The current code coverage of the `Ocelot`_ project is around 85-86%. The coverage threshold is subject to change in upcoming releases.
  All `Coveralls`_ builds can be viewed by navigating to the `ThreeMammals/Ocelot <https://coveralls.io/github/ThreeMammals/Ocelot>`_ project on Coveralls.io.

.. _b-architecture-support:

Architecture support [#f1]_
---------------------------

In :ref:`CI/CD <b-with-ci-cd>` environment the build matrices test ``net10.0`` and ``net11.0`` applications on X64 runners and validate ARM64 builds on Windows, Linux, and macOS ARM64 runners.
The PR_ workflow tests the .NET 11 target, while the Develop_ and Release_ workflows test both .NET 10 and .NET 11.
Each matrix entry is named by operating system and architecture, for example ``build (ubuntu-arm64, net11)``,
and ARM64-specific publish steps (named ``Publish {matrix.os} {matrix.arch}``) use the ``win-arm64``, ``linux-arm64``, or ``osx-arm64`` runtime identifier.
These publish steps verify dependencies and native assets for the target platform; they publish temporary output inside the GitHub Actions workspace and do not replace the normal NuGet assembly.

The `Ocelot <https://www.nuget.org/packages/Ocelot/>`__ NuGet package remains architecture-neutral.
It contains managed assemblies for the supported ``net10.0`` and ``net11.0`` target frameworks.
No ARM64-specific DLL or separate ARM64 NuGet package is required for the managed package because the .NET runtime JIT-compiles the architecture-neutral IL on the target device.
Native ARM64 support is therefore validated through native runner build, test, and publish jobs across Windows, Linux, and macOS.

Documentation
-------------
.. _docs: https://github.com/ThreeMammals/Ocelot/tree/main/docs
.. _.readthedocs.yaml: https://github.com/ThreeMammals/Ocelot/blob/main/docs/.readthedocs.yaml
.. _Read the Docs: https://about.readthedocs.com
.. _Ocelot app: https://app.readthedocs.org/projects/ocelot/
.. _README: https://github.com/ThreeMammals/Ocelot/blob/main/docs/readme.md
.. _Ocelot README: https://github.com/ThreeMammals/Ocelot/blob/main/README.md
.. |ReleaseDocs| image:: https://readthedocs.org/projects/ocelot/badge/?version=latest&style=flat-square
  :target: https://app.readthedocs.org/projects/ocelot/builds/?version__slug=latest
  :alt: ReadTheDocs Status
  :class: img-valign-middle
.. |DevelopDocs| image:: https://readthedocs.org/projects/ocelot/badge/?version=develop&style=flat-square
  :target: https://app.readthedocs.org/projects/ocelot/builds/?version__slug=develop
  :alt: ReadTheDocs Status
  :class: img-valign-middle
.. _break3: http://break.do

  | Folder: ./`docs`_
  | Dashboard: `Ocelot app`_ project

Documentation building is configured using the '`.readthedocs.yaml`_' integration file, which allows builds to run separately via the `Read the Docs`_ publisher.
All build artifacts and document sources are located in the '`docs`_' folder.
More details on the documentation build process can be found in the `README`_.

  **Note 1**: Documentation builds have a dedicated status badges in `Ocelot README`_: the `Develop`_ |DevelopDocs| button and the `Release`_ |ReleaseDocs| button.

  **Note**: Documentation can be easily built locally in a terminal from the '`docs`_' folder by running the ``make.sh`` or ``make.bat`` scripts.
  The resulting documentation build files will be located in the ``./docs/_build`` folder, with the HTML documentation specifically written to the ``./docs/_build/html`` folder.

.. _b-testing:

Testing
-------
.. _'build' job: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+build%3A+path%3A%2F%5E%5C.github%5C%2Fworkflows%5C%2F%2F&type=code
.. _Unit Tests: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22Unit+Tests%22+path%3A%2F%5E%5C.github%5C%2Fworkflows%5C%2F%2F&type=code
.. _Acceptance Tests: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22Acceptance+Tests%22+path%3A%2F%5E%5C.github%5C%2Fworkflows%5C%2F%2F&type=code
.. _'build-cake' job: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22-cake%3A%22+path%3A%2F%5E%5C.github%5C%2Fworkflows%5C%2F%2F&type=code
.. _Cake Build: https://github.com/search?q=repo%3AThreeMammals%2FOcelot+%22cake-build%2F%22+path%3A%2F%5E%5C.github%5C%2Fworkflows%5C%2F%2F&type=code

The tests should run and function correctly as part of the *building* process using the ``dotnet test`` command.
You can also run them in Visual Studio IDE within the Test Explorer window. :sup:`1`

Depending on your build scenario, `Ocelot`_ *testing* can be performed as follows.

:ref:`b-in-ide`: Simply run tests via the Test Explorer window of Visual Studio IDE. :sup:`1`

:ref:`b-in-terminal`: There are two main approaches:

1. Run the ``dotnet test`` command to perform all tests (unit, integration, and acceptance):

   .. code-block:: shell

      dotnet test -f net11.0 ./Ocelot.slnx

   Or run tests separately per project:

   .. code-block:: shell

      dotnet test -f net11.0 ./unit/Ocelot.UnitTests.csproj  # Unit tests only
      dotnet test -f net11.0 ./acceptance/Ocelot.Acceptance.csproj  # Acceptance tests only

2. Run ``dotnet cake`` command: ``dotnet cake --target=Tests`` to perform all tests (unit, integration and acceptance).
   Or run tests separately per *testing* project:

   .. code-block:: shell

      dotnet cake --target=UnitTests # unit tests only
      dotnet cake --target=AcceptanceTests # acceptance tests only

:ref:`b-with-docker`: This approach is not recommended.
Instead, perform automated testing :ref:`b-with-ci-cd` or opt for :ref:`b-in-terminal`-based testing, which is a more advanced method.

:ref:`b-with-ci-cd`: In `GitHub Actions`_ `workflows`_, the *testing* process consists of separate testing steps, organized per job:

* In the `'build' job`_: There are '`Unit Tests`_' and '`Acceptance Tests`_' steps.
* In the `'build-cake' job`_: There is a '`Cake Build`_' step responsible for performing tests internally.

.. note::
  :sup:`1` Running `acceptance <https://github.com/ThreeMammals/Ocelot/tree/develop/acceptance>`_ tests in a local IDE environment has :ref:`b-gotchas` on Windows because of possible active application-control or corporate policies.
  Running the tests in a local terminal is free of those :ref:`b-gotchas` (see point 1).

.. _b-code-coverage:

Code Coverage
-------------

Continuously merging ``develop`` into the feature branch is the recommended practice.
After a successful build, the developer should review the unit tests and work toward achieving a green status for code coverage in CI/CD.

Do you know how to generate local code coverage reports using the `dotnet-reportgenerator-globaltool <https://www.nuget.org/packages/dotnet-reportgenerator-globaltool>`_?

1. In the root folder, the ``tools`` folder must be created after running the ``dotnet tool restore`` command, and the ``reportgenerator`` command should then be functional.

2. To use ``reportgenerator``, you must first create a Coverlet XML report file (code coverage report) via the ``dotnet test`` command for the unit testing project (part of :ref:`b-testing`).

For example:

.. code-block:: shell

  dotnet test --project .\unit\Ocelot.UnitTests.csproj --coverlet --framework net11.0 --coverlet-include "[Ocelot*]*" --coverlet-exclude "[Ocelot.Testing]*"

This generates a report in the ``unit\bin\Debug\net11.0\TestResults\`` folder.
Use it for the ``-reports`` argument in the following command:

.. code-block:: shell

  reportgenerator -reports:D:\github\ThreeMammals\Ocelot\unit\bin\Debug\net11.0\TestResults\coverage.cobertura.300726085513082.xml -targetdir:coveragereport -filefilters:-*.g.cs

Note that ``-reports`` value must be an absolute path to the ``coverage.cobertura.*.xml`` file.
Finally, it generates HTML webpages. Navigate to ``index.html``.

The alternative to manually generating an HTML coverage report is opening the ``coverage.cobertura.*.xml`` file in Visual Studio 2026 IDE via the "Code Coverage Results" window:

* Menu → Test → Code Coverage Results → Import Results → Open ``coverage.cobertura.*.xml`` file.

This approach is useful for directly navigating to the class, applying code coverage, and highlighting both covered and uncovered lines, right inside Visual Studio 2026 IDE.

SSL certificate
---------------

To create a certificate for :ref:`b-testing`, you can use `OpenSSL <https://www.openssl.org/>`_:

* Install the `openssl <https://github.com/openssl/openssl>`__ package (if you are using Windows, download the binaries `here <https://www.openssl.org/source/>`_).
* Generate a private key:

  .. code-block:: bash

    openssl genrsa 2048 > private.pem

* Generate a self-signed certificate:

  .. code-block:: bash

    openssl req -x509 -days 1000 -new -key private.pem -out public.pem

* If needed, create a PFX file:

  .. code-block:: bash

    openssl pkcs12 -export -in public.pem -inkey private.pem -out mycert.pfx

.. _b-gotchas:

Gotchas
-------

To be aware of the following gotchas when building `Ocelot`_:

.. admonition:: Gotcha 1
  :class: warning

  An application-control (corporate) policy on Windows OS machine usually blocks `acceptance`_ test hosts.
  Ocelot `acceptance`_ tests use custom development SSL certificate and custom DNS records.

When an Ocelot developer runs a freshly cloned repo on Windows 10/11, the Visual Studio IDE testing session for `acceptance`_ tests opens a pop-up window to accept the "Three Mammals" certificate, which is part of the repository.
Thus, the user must accept this development "Three Mammals" certificate (network) because it connects to a local domain alias in the local DNS file, a.k.a. the ``hosts`` file, which should have the following DNS record:

.. code-block:: text

  # localhost name resolution is handled within DNS itself.
  127.0.0.1   threemammals.com
  # ::1       localhost

.. _break4: http://break.do

  **Note**: This is the ``c:\Windows\System32\drivers\etc\hosts`` file on Windows.
  It is better to comment out the ``::1 localhost`` record to avoid IPv6 issues with the `acceptance`_ tests.
  That way, only the IPv4 record is used for the ``threemammals.com`` alias.
  Afterwards, the developer may see the ``threemammals.com`` alias as a ghost network in some reporting tools,
  but that is OK because you hacked the Windows DNS configuration yourself :)

So, the development certificate must be signed for ``threemammals.com`` (it doesn't exist on the web), which some `acceptance`_ tests connect to.
These tests must connect only locally, via the DNS alias, to validate the development certificates successfully.
Our CI/CD scripts add a ``threemammals.com`` record to the local OS DNS system.
A developer can update the local DNS system once and then forget about it.
After cloning the Ocelot repository and building it, when running the `acceptance`_ tests, just accept this ghost "Three Mammals" network (Windows) and forget about it too.
Unfortunately, the Visual Studio IDE respects local policies. The scripts only need a local DNS record, and nothing more.

"""" 

.. [#f1] The ":ref:`ARM64 architecture support <b-architecture-support>`" enhancement of workflows was proposed in pull request 2462_ and released in version `26.0`_.

.. _2462: https://github.com/ThreeMammals/Ocelot/pull/2462
.. _26.0: https://github.com/ThreeMammals/Ocelot/releases/tag/26.0.0
