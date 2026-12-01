# Testcontainers Showcase

A C# sample repository exploring integration testing with [Testcontainers for .NET](https://dotnet.testcontainers.org/), SQL Server, and ASP.NET Core.

The examples use a small book catalogue to show how the same application can be tested at different boundaries, from direct database access to a containerized HTTP API. Tests create their own database infrastructure; no existing SQL Server instance is required.

## Examples

| Project | Scope |
| --- | --- |
| `tests\01.ContainerBasics` | Start a SQL Server container, execute a query, and create and query a seeded database. Each test owns its container. |
| `tests\02.ServiceMethod` | Test `BookStore` methods against SQL Server using a shared, seeded class fixture. |
| `tests\03.HttpService` | Test HTTP endpoints through `WebApplicationFactory`, with the application running in-process and SQL Server in Docker. |
| `tests\04.EndToEnd` | Run both the API and SQL Server in Docker, exercise the API over HTTP, and verify persisted data directly. |

The application exposes `GET /books`, `GET /books/{id}`, and `POST /books`. It uses parameterized SQL through `Microsoft.Data.SqlClient`. The test fixtures create and seed the database.

## Requirements

- .NET 10 SDK compatible with `global.json`.
- PowerShell 7 or later.
- Docker CLI and a running Docker engine configured for Linux x64 containers, with at least 4 GiB of memory available to the engine.
- Network access to NuGet, Microsoft Container Registry, and Docker Hub.

## Getting started

Clone the repository and run these commands from its root:

```powershell
pwsh -File .\scripts\Prepare-Demo.ps1 -Profile public
pwsh -File .\scripts\Run-Demo.ps1 -Stage All -Profile public
```

Preparation checks the SDK and Docker environment, pulls the required images, restores and builds the solution, and builds the local API image used by the end-to-end tests. The runner executes the four test projects sequentially and stops if a project fails.

To run a single example after preparation:

```powershell
pwsh -File .\scripts\Run-Demo.ps1 -Stage 2 -Profile public
```

For examples 1-3 only, skip the API image build:

```powershell
pwsh -File .\scripts\Prepare-Demo.ps1 -Profile public -DependenciesOnly
pwsh -File .\scripts\Run-Demo.ps1 -Stage 3 -Profile public
```

Individual projects can also be run directly with the Microsoft.Testing.Platform runner:

```powershell
dotnet test --project .\tests\02.ServiceMethod\ServiceMethod.Tests.csproj
```

The script runner skips restore and build, so rerun preparation after changing code. Changes to the application also require rebuilding the API image before running example 4.

## Repository structure

- `src\BookCatalogue`: the minimal API and database access code.
- `tests\01.ContainerBasics` through `tests\04.EndToEnd`: the four examples.
- `tests\Showcase.Support`: shared image configuration, database setup, and seed data.
- `scripts`: preparation and test-runner scripts.
- `demo-images.json`: public container image references used by preparation and the shared fixtures.
- `Directory.Packages.props`: centralized NuGet package versions.

Example 1 is intentionally self-contained and declares its SQL Server image directly. The remaining examples use `demo-images.json`; `public` is the only supported image profile.

## Container lifecycle

Tests use dynamically mapped ports and disposable database instances. Containers and the end-to-end Docker network are released when their owning test or fixture is disposed. Testcontainers' resource reaper provides additional cleanup for interrupted runs.

Some tests pause when a debugger is attached and print connection details for their disposable SQL Server instance. Continue execution to allow cleanup. These examples are intended for local development and must not be pointed at production databases.
