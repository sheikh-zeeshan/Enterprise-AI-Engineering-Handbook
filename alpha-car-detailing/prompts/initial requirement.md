# Task: Initialize Production-Grade .NET Solution Architecture, Guardrails & Observability

Inspect the current repository. Initialize (or retrofit) the .NET solution with strict static analysis, centralized build settings, Clean Architecture tests, structured observability, health checks, environment configuration, and CI quality gates.

Execute these tasks sequentially and verify that the solution builds with **zero warnings** and passes all tests before finishing.

---

## 1. Solution Structure & Centralized Build (`Directory.Build.props` & `.editorconfig`)

- **Solution Layout**: Ensure a clean solution layout separating `src/` (e.g., `Domain`, `Application`, `Infrastructure`, `Api`/`Web`) and `tests/` (e.g., `ArchitectureTests`, `UnitTests`). If projects already exist, adapt to their current names without breaking existing code.
- **`.editorconfig`**: Create a comprehensive root `.editorconfig` enforcing C# formatting, indentation (4 spaces), `var` preferences, explicit accessibility modifiers, `this.` qualification rules, and naming conventions (PascalCase for types/methods/properties, `_camelCase` for private fields, `I` prefix for interfaces).
- **`Directory.Build.props`**: Create a root `Directory.Build.props` applied to all projects in the solution:
  - Set `<TargetFramework>` consistently (use existing TFM or latest LTS/STS SDK installed).
  - Enable `<Nullable>enable</Nullable>` and `<ImplicitUsings>enable</ImplicitUsings>`.
  - Enforce `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` and `<AnalysisLevel>latest-recommended</AnalysisLevel>`.
  - Enable `<EnforceCodeStyleInBuild>true</EnforceCodeStyleInBuild>` and `<GenerateDocumentationFile>true</GenerateDocumentationFile>` (suppress `CS1591` globally in `.editorconfig` or `Directory.Build.props` if XML comments are not required on every member).
- **Central Package Management**: Create `Directory.Packages.props` (`<ManagePackageVersionsCentrally>true</ManagePackageVersionsCentrally>`) to unify NuGet package versions across all projects.

## 2. Static Analysis (`StyleCop.Analyzers` & `SonarAnalyzer.CSharp`)

- Add `StyleCop.Analyzers` and `SonarAnalyzer.CSharp` to `Directory.Build.props` so every project inherits them automatically.
- Add a shared `stylecop.json` linked across all projects via `Directory.Build.props` (configure `usingDirectivesPlacement: "outsideNamespace"`, disable file header requirements if no copyright header is desired).
- Tune conflicting rules in `.editorconfig` (e.g., StyleCop vs. `.editorconfig` spacing/ordering rules) so analyzers work together cleanly.
- Fix all existing analyzer warnings across the codebase. **Do NOT use `#pragma warning disable`, `[SuppressMessage]`, or `!` null-forgiving hacks.**

## 3. Architecture Tests (`NetArchTest.Rules`)

- Create a dedicated test project `tests/ArchitectureTests` using xUnit and `NetArchTest.Rules`.
- Implement automated architecture tests enforcing:
  1. **Dependency Direction**:
     - `Domain` must NOT depend on `Application`, `Infrastructure`, or `Api`.
     - `Application` must NOT depend on `Infrastructure` or `Api`.
     - `Infrastructure` must NOT depend on `Api`.
  2. **Layer Isolation**: API endpoints/controllers must not directly reference repositories or `DbContext` (must go through Application handlers/services).
  3. **Naming & Design Conventions**: Interfaces start with `I`, handlers/controllers/validators follow consistent suffixes, and domain entities/events are properly encapsulated.

## 4. Environment Configuration & `.env` Support

- Create `.env.example` at the repository root documenting all required environment variables (ASPNETCORE_ENVIRONMENT, ConnectionStrings, Serilog levels, OTEL endpoints, API keys) with safe placeholder values.
- Ensure `.env` (and `.env.*` except `.env.example`) is listed in `.gitignore`.
- Configure the entry-point project to load `.env` in local development (using `DotNetEnv` or lightweight startup loader) alongside standard `appsettings.json`, `appsettings.Development.json`, `appsettings.Staging.json`, and `appsettings.Production.json` files.
- Bind configuration using strongly-typed `IOptions<T>` classes with `ValidateDataAnnotations()` and `ValidateOnStart()`.

## 5. Logging (`Serilog`), Correlation IDs & Health Checks

- **Serilog**:
  - Replace the default .NET logger with `Serilog.AspNetCore`.
  - Configure Serilog via `appsettings.{Environment}.json` (Console sink with structured output for Development; JSON compact formatting for Staging/Production).
  - Enrich logs with `FromLogContext`, `WithMachineName`, `WithEnvironmentName`, and `WithThreadId`.
  - Add request logging (`app.UseSerilogRequestLogging()`), excluding noisy `/health` endpoints from routine info logs.
  - Ensure sensitive data (passwords, tokens, PII) is never logged in plain text.
- **Correlation IDs**:
  - Add middleware that reads `X-Correlation-ID` from incoming HTTP request headers (or generates a new GUID/Activity ID if absent), pushes `CorrelationId` into Serilog's `LogContext`, and echoes `X-Correlation-ID` back on the HTTP response header.
- **Health Checks**:
  - Configure `AddHealthChecks()` with liveness (`/health/live`) and readiness (`/health/ready`) endpoints returning structured JSON status payloads.

## 6. OpenTelemetry (`OTEL`) Basics

- Configure OpenTelemetry in `Program.cs` (or an extension method `AddObservability()`) using `OpenTelemetry.Extensions.Hosting`:
  - **Tracing**: Add ASP.NET Core instrumentation, HttpClient instrumentation, and custom `ActivitySource` setup.
  - **Metrics**: Add ASP.NET Core, HttpClient, and .NET Runtime metrics.
  - **Exporters**: Configure OTLP exporter (`OpenTelemetry.Exporter.OpenTelemetryProtocol`) driven by configuration (`OTEL_EXPORTER_OTLP_ENDPOINT`), with console exporter fallback in Development if no endpoint is set.

## 7. CI Quality Gate (GitHub Actions)

- Create `.github/workflows/ci.yml` that runs on every `push` and `pull_request` to `main`:
  1. Checkout & setup .NET SDK.
  2. `dotnet restore --locked-mode` (or standard `dotnet restore`).
  3. `dotnet format --verify-no-changes` (fails build on formatting drift).
  4. `dotnet build --configuration Release --no-restore -warnaserror` (runs all StyleCop, Sonar, and compiler analyzers).
  5. `dotnet test --configuration Release --no-build` (runs Architecture Tests and Unit Tests).

---

## Verification & Guardrails (Mandatory)

Before concluding, run and verify:

1. `dotnet format --verify-no-changes` exits with code `0`.
2. `dotnet build --configuration Release -warnaserror` succeeds with **0 warnings and 0 errors**.
3. `dotnet test --configuration Release` passes all architecture and unit tests.
4. Summarize every file created/modified and list any analyzer rules that were tuned.
