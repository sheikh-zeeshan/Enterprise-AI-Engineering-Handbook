# Alpha Car Detailing: Chapter-by-Chapter Development Plan

Handbook: *Enterprise AI Engineering Handbook* (`C:\AIHandbook`, chapters 00 to 55)
Prepared: 6 December 2026 · Status: **draft for zeeshan's review** · Repo revision read: `d43f776`

This plan says, for every chapter, what exists at the end of it on both sides of the repository:

- **App (Alpha Car Detailing):** projects, use cases (`UC-xx.yy`), business rules (`BR`), capacity rules (`CAP`), migrations and tests.
- **Agentic side:** Harness assets, `AGENTS.md`/`CLAUDE.md`, `.claude/rules`, Skills, role and task Prompts, Steering Notes, knowledge sources, commands, hooks and validation.

It follows the confirmed stack, not the old .NET 10/SQLite scaffold. Where the book text still describes the old scaffold, the chapter entry says so under **Book text to update**.

---

> **Consolidation status (12 December 2026):** This document remains a separate alternative draft awaiting review. Its existing proposals are preserved, including unresolved alternatives; this consolidation does not approve the runtime, architecture or reset strategy. References now point to canonical documentation locations. Working-tree observations in this dated draft remain historical.

## 1. How to read this plan

### 1.1 Two milestone tracks

The repo has two milestone schemes. This plan keeps both and uses a prefix so they never get mixed up.

| Prefix | Source | What it tracks |
|---|---|---|
| **Book M0–M5** | `docs/plans/chapter-to-code-plan.md` | Chapter groups 1–7, 8–11, 12–21, 22–28, 29–35, 36–45 |
| **Book M6** | *New in this plan* | Chapters 46–55 (Part VII). The existing plan stops at 45 |
| **App M0–M15** | `alpha-car-detailing/DEVELOPMENT-START-GUIDE.md` | Business phases 1–15 from `alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md` §8 |

### 1.2 Milestone map at a glance

| Book milestone | Chapters | App milestones finished | Use cases finished | Git tag |
|---|---|---|---|---|
| Book M0 · Baseline | 00–07 | App M0, most of App M1 | UC-01.01, UC-01.02 | `companion/ch07` |
| Book M1 · Context | 08–11 | App M1, App M2 | UC-01.03, UC-02.01–03 | `companion/ch11` |
| Book M2 · Harness | 12–21 | App M3, M4, M5 (part), M6, M7 | UC-03.01–03, UC-04.01–02, UC-05.01, UC-06.01–03, UC-07.01–03 | `companion/ch21` |
| Book M3 · Claude workflows | 22–28 | App M5, App M10 | UC-05.02, UC-10.01–02 | `companion/ch28` |
| Book M4 · Governance | 29–35 | App M8, M9, M11, M12 (start) | UC-08.01–02, UC-09.01–04, UC-11.01–03, UC-12.01 | `companion/ch35` |
| Book M5 · Learning | 36–45 | App M12, App M14 | UC-12.02–03, UC-14.01–02 | `companion/ch45` |
| Book M6 · Production architecture | 46–55 | App M13, App M15 (optional) | UC-13.01–02, UC-15.0x | `companion/ch55` |

The App order differs from the start guide in two places, on purpose, because the chapters need it:

1. **Booking policies (App M6) and capacity (App M7) come before authentication (App M8).** The start guide allows a trusted local prototype with a development identity fixture. JWT arrives at Ch 30, before any shared environment.
2. **Notifications (App M13) comes last.** It is the natural first separately deployed service for Ch 49–50. The outbox table itself arrives early (Ch 25) because Ch 25, 41 and 44 need booking events.

### 1.3 Confirmed stack (applies from Ch 01)

| Area | Decision | Phase marker |
|---|---|---|
| Runtime | .NET 11 / C# 15, nullable on, warnings as errors | from Ch 01 |
| Solution | One solution, Clean Architecture, 4 projects: Api, Application, Domain, Infrastructure. Vertical slices in `Application/Features/<Capability>/<UseCase>/` | from Ch 01 |
| Data | SQL Server, EF Core code-first migrations, one database, one schema per capability (`booking`, `catalog`, `station`, `customer`, …) | from Ch 05 |
| HTTP | Controllers first. Selected endpoints move to Minimal APIs later; both styles coexist | Minimal APIs from Ch 22 |
| Dispatch | Controllers inject handlers directly. In-house CQRS dispatcher later. **Never MediatR** | dispatcher from Ch 24 |
| Errors | In-house `Result`/`Result<T>` + `ErrorType` → one mapper → real status codes + RFC 9457 ProblemDetails | from Ch 02 |
| Auth | None in baseline (dev identity fixture). JWT later | JWT from Ch 30 |
| Tests | xUnit, Shouldly, FakeItEasy, WebApplicationFactory, Testcontainers (SQL Server), NetArchTest architecture tests | from Ch 01–05 |
| Agent files | Every `CLAUDE.md` is a thin file that imports its sibling `AGENTS.md` with `@AGENTS.md` | from Ch 01 |
| Behaviour | Karpathy guidelines as `.claude/rules/behavior.md` | from Ch 01 |

### 1.4 Decisions this plan makes (please confirm or change)

| # | Decision | Why | Alternative |
|---|---|---|---|
| D1 | **Modular monolith in 4 projects named `AlphaCarDetailing.Api/Application/Domain/Infrastructure`** under `alpha-car-detailing/src/`. Capabilities (Booking, Catalog, Station, Customer, Fleet, Billing, …) are feature folders and SQL schemas, not separate project sets. | Matches "Clean Architecture, 4 projects" and the hierarchy doc. Avoids 30+ projects before Ch 49 decides what to deploy separately. | Keep the old `src/Services/Booking/AlphaCarDetailing.Booking.*` names. That keeps 162 book references valid but puts Customer and Billing code inside "Booking" projects. |
| D2 | **Notifications is extracted as the first separate service at Ch 49**, with its own 4 projects (Worker host instead of Api). | Ch 49–50 teach extraction and events; Notifications has the cleanest boundary. | Extract Billing instead. |
| D3 | **Two `.claude/` folders.** `C:\AIHandbook\.claude\` for book authoring; `alpha-car-detailing\.claude\` for app work. Launch Claude Code from `alpha-car-detailing\` for app tasks. | Claude Code reads `.claude/` rules, settings and skills from the folder it starts in. | One root `.claude/` with path rules scoped to `alpha-car-detailing/**`. |
| D4 | **Vendor-neutral Skills stay canonical in `alpha-car-detailing/skills/`** (Ch 07). Ch 23 adds thin Claude wrappers in `.claude/skills/` that point to them. | One source of truth; Codex and Copilot read the neutral copy. | Make `.claude/skills/` canonical and point `AGENTS.md` at it. |
| D5 | **Shared, cross-app Harness assets live at repo root** (`harness/`, `prompts/`, root `skills/`); **app-specific ones live under `alpha-car-detailing/`**. | Same split the Ch 1–10 artifacts doc already uses. | — |
| D6 | **Solution file `AlphaCarDetailing.slnx`** (new XML format) | Default in recent SDKs | Keep `.sln` |

---

## 2. Before Chapter 01: clean-slate rules

The old code is months old and you plan to delete it. Nothing in this plan touches the repo until you say so. When you do:

1. Commit the untracked files first: `alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md`, `alpha-car-detailing/DEVELOPMENT-START-GUIDE.md`, `prompts/tasks/repository-discovery.md`, `prompts/tasks/repository-discovery.md`. Tag the current state `legacy/pre-reset` so the old scaffold stays recoverable.
2. Delete `alpha-car-detailing/src/`, `alpha-car-detailing/tests/`, the old `AlphaCarDetailing.sln`, `.vs/`, `.idea/`, and generated `bin/`/`obj/` and local SQLite files.
3. Keep `alpha-car-detailing/docs/`, `instructions/`, `skills/`, `scripts/` and the ADRs. They are rewritten chapter by chapter below, not thrown away.
4. Delete the nested `alpha-car-detailing/.github/workflows/build.yml` only after the root CI workflow replaces it (Ch 04).

---

## 3. Baseline solution structure (end of Chapter 07)

This is the tree at the first verified checkpoint, `companion/ch07`. Files marked `(Ch NN)` appear in that chapter.

```text
C:\AIHandbook\
├── AGENTS.md                         (Ch 01) handbook repo map, authoring rules, pointer to app
├── CLAUDE.md                         (Ch 01) @AGENTS.md + Claude-only notes
├── .claude\
│   └── rules\behavior.md             (Ch 01) Karpathy guidelines (authoring sessions)
├── .github\
│   ├── workflows\alpha-car-detailing-ci.yml   (Ch 04)
│   └── pull_request_template.md               (Ch 04)
├── book\  planning\  templates\  diagrams\  images\  references\
├── examples\
│   ├── ch01-baseline\ … ch07-skills\ (Ch 01–07) one lab per chapter
├── harness\                          (placeholders until Ch 09/12)
├── prompts\tasks\repository-discovery.md      (exists, Ch 05 revises)
└── alpha-car-detailing\
    ├── AGENTS.md                     (Ch 01, grows to ~75 lines by Ch 06)
    ├── CLAUDE.md                     (Ch 01) @AGENTS.md
    ├── CLAUDE.local.md.example       (Ch 01) CLAUDE.local.md itself is gitignored
    ├── AlphaCarDetailing.slnx        (Ch 01)
    ├── global.json                   (Ch 01) .NET 11 SDK
    ├── Directory.Build.props         (Ch 01) net11.0, Nullable, TreatWarningsAsErrors, AnalysisLevel
    ├── Directory.Packages.props      (Ch 01) central package versions
    ├── .editorconfig                 (Ch 01)
    ├── .claude\
    │   ├── settings.json             (Ch 06) Stop hook, permissions.deny on Migrations
    │   └── rules\
    │       ├── behavior.md           (Ch 01)
    │       ├── results-and-errors.md (Ch 02)
    │       ├── controllers.md        (Ch 06)
    │       ├── features.md           (Ch 06)
    │       ├── ef-core.md            (Ch 06)
    │       └── testing.md            (Ch 06)
    ├── src\
    │   ├── AlphaCarDetailing.Domain\
    │   │   ├── AGENTS.md + CLAUDE.md (Ch 04)
    │   │   ├── Common\  Result.cs Error.cs ErrorType.cs Entity.cs AggregateRoot.cs  (Ch 02–03)
    │   │   ├── Shared\  VehicleRegistrationNumber.cs Money.cs TimeWindow.cs StronglyTypedIds.cs (Ch 02–03)
    │   │   └── Bookings\ Booking.cs BookingItem.cs BayReservation.cs ReservedSlot.cs
    │   │                 BookingStatus.cs BookingErrors.cs (Ch 06)
    │   ├── AlphaCarDetailing.Application\
    │   │   ├── AGENTS.md + CLAUDE.md (Ch 04)
    │   │   ├── Abstractions\ IAppDbContext.cs IUnitOfWork.cs IIdempotencyStore.cs ICurrentActor.cs (Ch 06–07)
    │   │   ├── DependencyInjection.cs
    │   │   └── Features\Bookings\
    │   │       ├── CreateBooking\ CreateBookingCommand.cs CreateBookingHandler.cs
    │   │       │                  CreateBookingValidator.cs CreateBookingResponse.cs (Ch 07) ← reference slice
    │   │       └── GetBooking\    GetBookingQuery.cs GetBookingHandler.cs BookingDetailsResponse.cs (Ch 07)
    │   ├── AlphaCarDetailing.Infrastructure\
    │   │   ├── AGENTS.md + CLAUDE.md (Ch 04)
    │   │   ├── Persistence\ AppDbContext.cs
    │   │   │   ├── Configurations\Booking\*.cs Catalog\*.cs Station\*.cs Customer\*.cs (Ch 05–07)
    │   │   │   ├── Migrations\  0001_InitialSchemas (Ch 05), 0002_BookingAggregate (Ch 06), 0003_Idempotency (Ch 07)
    │   │   │   └── Seed\DevelopmentSeed.cs (Ch 05) fixed ids: customer, vehicle, station, service, bays, actor
    │   │   ├── Identity\DevelopmentActor.cs (Ch 05)
    │   │   └── DependencyInjection.cs
    │   └── AlphaCarDetailing.Api\
    │       ├── AGENTS.md + CLAUDE.md (Ch 04)
    │       ├── Program.cs  appsettings.json  (Ch 01)
    │       ├── Http\ ResultHttpMapper.cs ResultExtensions.cs GlobalExceptionHandler.cs (Ch 02)
    │       └── Controllers\ BookingsController.cs (Ch 07)
    ├── tests\
    │   ├── AGENTS.md + CLAUDE.md     (Ch 04)
    │   ├── AlphaCarDetailing.UnitTests\         (Ch 01) xUnit, Shouldly, FakeItEasy
    │   ├── AlphaCarDetailing.IntegrationTests\  (Ch 05) WebApplicationFactory + Testcontainers SQL Server
    │   │   └── Fixtures\ AlphaApiFactory.cs SqlServerFixture.cs FakeTimeProvider setup
    │   └── AlphaCarDetailing.ArchitectureTests\ (Ch 04) NetArchTest
    ├── docs\
    │   ├── adr\ 0001-use-clean-architecture.md (keep) 0002-defer-cqrs.md (keep, amended)
    │   │        0003-dotnet-11.md 0004-sql-server-schemas.md 0005-result-pattern.md (Ch 01–02)
    │   ├── agents\ architecture.md error-handling.md adding-a-feature.md
    │   │           domain-glossary.md roadmap-phases.md (Ch 04–07)
    │   ├── ai-development\agent-workflow.md completion-record-template.md (Ch 02)
    │   ├── architecture\ data-ownership.md (Ch 05)
    │   ├── business\business-overview.md  domain-overview.md (keep, update Ch 01)
    │   ├── repository-discovery\ repository-map.md build-and-test-guide.md risk-and-unknowns-register.md (Ch 05)
    │   └── use-cases\ UC-01.01-create-individual-booking.md UC-01.02-view-booking.md (Ch 07)
    ├── instructions\ architecture.md coding-standards.md testing.md skills.md (rewritten Ch 06)
    │                 api.md validation-map.md (Ch 06)
    ├── skills\  catalog.md governance.md skill-template.md + 8 SKILL.md folders (rewritten Ch 07)
    ├── scripts\ build.ps1 test.ps1 verify.ps1 verify-environment.ps1 (Ch 02)
    │            discovery\ instructions\ skills\ validators (Ch 05–07)
    └── steering\ README.md (placeholder until Ch 10)
```

### Dependency rules (enforced by architecture tests from Ch 04)

- `Domain` references nothing in the solution and no EF Core or ASP.NET package.
- `Application` references `Domain` only.
- `Infrastructure` references `Application` (and through it `Domain`).
- `Api` references `Application` and `Infrastructure` (composition root only).
- Slices never call each other's handlers. Shared logic moves into `Domain`.

---

## 4. Where every Markdown file sits, in the order it is completed

This is the agentic "spine". Each row is created or first completed in the chapter shown. Later chapters revise many of them; revisions are listed in the chapter entries.

| Order | Chapter | File (relative to `C:\AIHandbook\`) | Kind |
|---|---|---|---|
| 1 | 00 | `docs/plans/chapter-development-plan.md` (this file) | Plan |
| 2 | 01 | `AGENTS.md`, `CLAUDE.md` | Root instructions (handbook) |
| 3 | 01 | `.claude/rules/behavior.md` | Always-on rule (authoring) |
| 4 | 01 | `alpha-car-detailing/AGENTS.md`, `alpha-car-detailing/CLAUDE.md` | App root instructions |
| 5 | 01 | `alpha-car-detailing/.claude/rules/behavior.md` | Always-on rule (app) |
| 6 | 01 | `alpha-car-detailing/CLAUDE.local.md.example` | Local file template |
| 7 | 01 | `alpha-car-detailing/docs/adr/0003-dotnet-11.md`, `0004-sql-server-schemas.md` | ADRs |
| 8 | 02 | `alpha-car-detailing/docs/adr/0005-result-pattern.md` | ADR |
| 9 | 02 | `alpha-car-detailing/.claude/rules/results-and-errors.md` | Path rule |
| 10 | 02 | `alpha-car-detailing/docs/agents/error-handling.md` | Deep dive |
| 11 | 02 | `alpha-car-detailing/docs/ai-development/agent-workflow.md`, `completion-record-template.md` | Workflow |
| 12 | 03 | `alpha-car-detailing/.github/copilot-instructions.md` → moved to `.github/copilot-instructions.md` at root (points to app `AGENTS.md`) | Platform entry |
| 13 | 03 | `examples/ch03-platform-comparison/task-contract.md` | Task contract |
| 14 | 04 | `alpha-car-detailing/src/*/AGENTS.md` + `CLAUDE.md` (4 pairs), `tests/AGENTS.md` + `CLAUDE.md` | Folder instructions |
| 15 | 04 | `alpha-car-detailing/docs/agents/architecture.md`, `roadmap-phases.md` | Deep dives |
| 16 | 04 | `.github/pull_request_template.md`, `CODEOWNERS` | Delivery controls |
| 17 | 05 | `alpha-car-detailing/docs/repository-discovery/*.md` (3 files, rewritten) | Discovery |
| 18 | 05 | `alpha-car-detailing/docs/architecture/data-ownership.md` | Architecture |
| 19 | 05 | `prompts/tasks/repository-discovery.md` (revised) | Task Prompt |
| 20 | 06 | `alpha-car-detailing/.claude/rules/controllers.md`, `features.md`, `ef-core.md`, `testing.md` | Path rules |
| 21 | 06 | `alpha-car-detailing/instructions/*.md` (rewritten) + `api.md`, `validation-map.md` | Instructions |
| 22 | 06 | `alpha-car-detailing/.claude/settings.json` | Hooks + permissions |
| 23 | 07 | `alpha-car-detailing/skills/*/SKILL.md` (8, rewritten), `catalog.md`, `governance.md` | Skills |
| 24 | 07 | `alpha-car-detailing/docs/agents/adding-a-feature.md`, `domain-glossary.md` | Deep dives |
| 25 | 07 | `alpha-car-detailing/docs/use-cases/UC-01.01-*.md`, `UC-01.02-*.md` | Use-case specs |
| 26 | 08 | `prompts/tasks/booking/ACD-BOOK-001-create-individual-booking.md` (retro record) | Task Prompt |
| 27 | 08 | `prompts/tasks/booking/ACD-BOOK-003-cancel-reschedule.md` | Task Prompt |
| 28 | 08 | `prompts/tasks/booking/ACD-BOOK-042-add-corporate-fleet-booking.md` + `ACD-BOOK-042/` pack | Task Prompt (blocked until Ch 15) |
| 29 | 08 | `prompts/tasks/booking/ACD-BASE-001-verify-booking-contract.md` | Task Prompt |
| 30 | 09 | `harness/roles/{lead,developer,reviewer,validator,evaluator,security,human-approver}.md` | Role contracts |
| 31 | 09 | `prompts/roles/*.md` (one invocation Prompt per role) | Role Prompts |
| 32 | 09 | `harness/schemas/handoff.schema.json`, `harness/roles/README.md` | Handoff contract |
| 33 | 10 | `alpha-car-detailing/steering/active/2027-Q1-fleet-booking.md`, `steering/templates/*.md` | Steering Notes |
| 34 | 10 | `harness/search/steering-note.md`, `proposed-steering-update.md` (rewritten for app) | Steering Notes |
| 35 | 11 | `alpha-car-detailing/knowledge/sources.yaml`, `knowledge/ACD-FLEET-284-manifest.md` | Knowledge sources |
| 36 | 12 | `harness/README.md` (rewritten), `harness/run.ps1`, `harness/runs/` (gitignored) | Harness runner |
| 37 | 13 | `harness/schemas/run-manifest.schema.json`, `harness/stages.md` | Harness architecture |
| 38 | 14–18 | `harness/gates/*.md`, `harness/rubrics/UC-05.01-fleet-booking.md` | Gates + rubrics |
| 39 | 19 | `harness/population/README.md`, `population/goals/*.json` | Population |
| 40 | 20 | `harness/metrics/README.md`, `metrics/definitions.md` | Metrics |
| 41 | 20.2 | `harness/scratchpad/README.md` | Run workspace |
| 42 | 21 | `harness/profiles/{booking,fleet,billing}.yaml` | Repo profiles |
| 43 | 22 | All `CLAUDE.md`/`AGENTS.md` audited; `.claude/rules/minimal-apis.md` | Instructions |
| 44 | 23 | `alpha-car-detailing/.claude/skills/*/SKILL.md` (wrappers) | Claude Skills |
| 45 | 24 | `alpha-car-detailing/.claude/commands/{discover,plan,implement,review,validate,evaluate,test,fix,goal}.md` | Claude Commands |
| 46 | 25 | `alpha-car-detailing/docs/agents/memory.md`, `docs/agents/user-level-claude.md` (Ch 22) | Memory |
| 47 | 26 | `alpha-car-detailing/.mcp.json`, `harness/tools/README.md` | Tools |
| 48 | 27 | `alpha-car-detailing/docs/plans/` + `.claude/rules/planning.md` | Planning |
| 49 | 28 | `docs/ai-development/enterprise-workflow.md` | Workflow |
| 50 | 29–35 | `governance/` folder: `ownership.md`, `approval-matrix.md`, `policies/*.yaml`, `controls-manifest.md`, `audit/README.md` | Governance |
| 51 | 30 | `alpha-car-detailing/.claude/rules/auth.md`, `instructions/security.md` | Path rule + instruction |
| 52 | 36–45 | `harness/memory/`, `harness/learning/`, `harness/proposals/`, `harness/graph/` READMEs and schemas | Learning |
| 53 | 46–55 | `alpha-car-detailing/docs/architecture/*.md`, `docs/contracts/events/*.json`, `docs/runbooks/*.md`, `harness/fleet/registry.yaml` | Architecture + fleet |

---

## 5. Chapter-by-chapter milestones

Every chapter entry has the same shape:

- **App builds** – code, use cases and tests that exist at the end of the chapter.
- **Agentic builds** – instructions, rules, Skills, Prompts, Roles, Steering Notes, Harness assets.
- **Lab** – the reader-facing folder under `examples/`.
- **Done when** – the checks that must pass before moving on.
- **Book text to update** – where the manuscript still describes the old scaffold.

A standard verification command set is referred to as **`verify-all`**:

```powershell
cd C:\AIHandbook\alpha-car-detailing
dotnet build AlphaCarDetailing.slnx
dotnet format AlphaCarDetailing.slnx --verify-no-changes
dotnet test tests/AlphaCarDetailing.UnitTests
dotnet test tests/AlphaCarDetailing.ArchitectureTests
dotnet test tests/AlphaCarDetailing.IntegrationTests   # needs Docker
```

`scripts/verify.ps1` wraps these from Ch 02 onward.

---

### Part 0 — Preparation

#### Ch 00 · Editorial Style Guide · Book M0 (prep) · App M0 (prep)

- **App builds:** nothing. The old scaffold is tagged `legacy/pre-reset` and deleted (with your approval).
- **Agentic builds:**
  - This plan saved as `docs/plans/chapter-development-plan.md`.
  - Untracked requirement and guide files committed.
  - `CHANGELOG.md` entry "Reset companion code to .NET 11 baseline".
- **Lab:** none (internal chapter).
- **Done when:** `git status` is clean; `legacy/pre-reset` tag exists; requirements file is tracked.
- **Book text to update:** style guide terms list gains `Result<T>`, `ErrorType`, `vertical slice`, `dispatcher`, "phase marker".

---

### Part I — Foundations (Book M0)

#### Ch 01 · The Evolution of Software Development · App M0

- **App builds:**
  - `AlphaCarDetailing.slnx`, `global.json` (.NET 11), `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`.
  - The 4 projects with correct references and an empty `DependencyInjection.cs` in Application and Infrastructure.
  - `Api/Program.cs` with controllers, `AddProblemDetails()`, OpenAPI, `/health/live` and `/health/ready`.
  - `tests/AlphaCarDetailing.UnitTests` with one smoke test (Shouldly).
- **Agentic builds:**
  - Root `AGENTS.md` + `CLAUDE.md` (handbook level, under 60 lines): repo purpose, folder map, book vs app, "app work starts in `alpha-car-detailing/`".
  - `alpha-car-detailing/AGENTS.md` first version: purpose, stack table, commands (build/test/run), Definition of done, **Current phase: Phase 1** block.
  - `alpha-car-detailing/CLAUDE.md`: `@AGENTS.md` plus Claude-only lines.
  - `.claude/rules/behavior.md` in both `.claude/` folders.
  - `CLAUDE.local.md.example`; `CLAUDE.local.md` added to `.gitignore`.
  - ADR 0003 (.NET 11), ADR 0004 (SQL Server, one database, schema per capability; supersedes SQLite).
  - `docs/business/business-overview.md` and `docs/domain-overview.md` updated to the requirements document.
- **Lab:** `examples/ch01-baseline/` – README, expected health responses, fleet-quota design exercise (design only).
- **Done when:** `dotnet build` and unit tests pass on .NET 11; API starts; `/health/live` returns 200; `/memory` in Claude Code lists root `CLAUDE.md`, `AGENTS.md` and `behavior.md`.
- **Book text to update:** .NET 10 → .NET 11; `src/Services/Booking/...` paths → `src/AlphaCarDetailing.*` (decision D1).

#### Ch 02 · Understanding AI Coding Agents · App M0

- **App builds:**
  - `Domain/Common/`: `Result`, `Result<T>`, `Error` (Code, Message, Type, field errors), `ErrorType` (Validation, NotFound, Conflict, BusinessRule, Unauthorized, Forbidden).
  - `Api/Http/ResultHttpMapper.cs`: one table ErrorType → status; `ToActionResult(this ControllerBase)`, `ToCreatedResult(...)`; `errorCode` in ProblemDetails extensions.
  - `GlobalExceptionHandler` (`IExceptionHandler`) → 500 with traceId, no stack trace.
  - `Domain/Shared/VehicleRegistrationNumber.cs` (first agent-assisted change): trim, upper-case, blank and >20 chars rejected via `Result`.
  - Tests: `ResultHttpMapperTests` (every ErrorType), `VehicleRegistrationNumberTests`.
- **Agentic builds:**
  - `scripts/build.ps1`, `test.ps1`, `verify.ps1` (build + format; exit code 2 on failure for the Stop hook later), `verify-environment.ps1`.
  - `docs/ai-development/agent-workflow.md`: inspect → plan → bounded edit → verify → review; who decides what.
  - `docs/ai-development/completion-record-template.md`: files read/changed, commands, exit codes, skipped checks, review state.
  - ADR 0005 Result pattern; `.claude/rules/results-and-errors.md` (paths: `src/**/*.cs`); `docs/agents/error-handling.md` (full status table, 400 vs 422).
- **Lab:** `examples/ch02-agent-workflow/` – read-only discovery task, implementation task, filled completion record.
- **Done when:** `verify.ps1` exits 0; mapper tests cover all 6 error types plus 200/201/204; a completion record exists for the value-object change.
- **Book text to update:** replace `DomainException → 400` examples with Result + ErrorType.

#### Ch 03 · Comparing AI Coding Platforms · App M0

- **App builds:**
  - `Domain/Shared/`: strongly typed ids (`BookingId`, `CustomerId`, `VehicleId`, `StationId`, `ServiceId`, `BayId`), `Money`, `TimeWindow` (15-minute aligned).
  - Unit tests for each. Same task given to Claude Code, Copilot and Codex (task contract below); best result merged.
- **Agentic builds:**
  - `.github/copilot-instructions.md` at repo root: 5 lines pointing to `alpha-car-detailing/AGENTS.md` (replaces the nested app copy).
  - `examples/ch03-platform-comparison/`: `task-contract.md`, `claude-task.md`, `copilot-task.md`, `codex-task.md`, `evaluation-rubric.md`, `observations-template.json`.
  - App `AGENTS.md` confirmed as the single source; no platform file restates rules.
- **Lab:** `examples/ch03-platform-comparison/`.
- **Done when:** value-object tests pass; each platform run is recorded or marked "not run"; no entry file contradicts `AGENTS.md`.
- **Book text to update:** .NET 10 mentions; entry-file examples should show `@AGENTS.md` import.

#### Ch 04 · Enterprise AI Engineering · App M0

- **App builds:**
  - `tests/AlphaCarDetailing.ArchitectureTests` (NetArchTest): Domain has no EF/ASP.NET; Application doesn't reference Infrastructure/Api; handlers end with `Handler`; controllers live in Api only.
  - Deliberate-violation fixture proves the tests fail.
- **Agentic builds:**
  - Folder `AGENTS.md` (15–25 lines) + one-line `CLAUDE.md` (`@AGENTS.md`) in each of the 4 `src/` projects and `tests/`.
  - `docs/agents/architecture.md` (layers, allowed references, list of arch tests) and `docs/agents/roadmap-phases.md` (Phase 1 current; Phase 2 Minimal APIs; Phase 3 dispatcher; Phase 4 JWT).
  - Root `.github/workflows/alpha-car-detailing-ci.yml` (working dir `alpha-car-detailing`, .NET 11, build + format + unit + arch + integration). Nested workflow deleted.
  - `.github/pull_request_template.md`, `CODEOWNERS`.
  - `examples/ch04-enterprise-engineering/`: capability map, asset catalog, ownership and approval matrix.
- **Lab:** trace a request API → Application → Domain and name the ADR behind each boundary.
- **Done when:** CI runs green on GitHub (not just locally); arch tests fail on the violation fixture.
- **Book text to update:** CI path; project list.

#### Ch 05 · Repository Discovery · App M0 → App M1 starts

- **App builds:**
  - SQL Server via EF Core: `AppDbContext`, schemas `booking`, `catalog`, `station`, `customer`.
  - Migration `0001_InitialSchemas`: Customer, Vehicle, CustomerVehicle, Station, StationHours, Bay, Service, ServiceVersion, ServicePrice (only the columns UC-01.01 needs).
  - `Seed/DevelopmentSeed.cs`: one individual customer + actor, one eligible vehicle, one station with hours, one versioned service and price, three staffed bays; fixed ids; applied by a script, not at startup.
  - `Identity/DevelopmentActor.cs` implementing `ICurrentActor` (Phase 1 stand-in for auth).
  - `tests/AlphaCarDetailing.IntegrationTests`: `SqlServerFixture` (Testcontainers), `AlphaApiFactory` (WebApplicationFactory), data reset per test, `FakeTimeProvider`. First test: migrations apply and seed loads.
- **Agentic builds:**
  - `docs/repository-discovery/repository-map.md`, `build-and-test-guide.md`, `risk-and-unknowns-register.md` rewritten for the new baseline.
  - `docs/architecture/data-ownership.md`: schema → owning capability → who may write.
  - `scripts/discovery/list-projects.ps1` updated; `prompts/tasks/repository-discovery.md` revised to the new paths.
  - `examples/ch05-repository-discovery/expected-inventory.json`.
- **Lab:** regenerate the inventory; it must match the solution exactly.
- **Done when:** `dotnet ef migrations script` reviewed; integration test passes against a SQL Server container; repository map cites only paths that exist.
- **Book text to update:** discovery examples that show SQLite and `EnsureCreated`.

#### Ch 06 · Instructions · App M1

- **App builds (Domain for UC-01.01):**
  - `Domain/Bookings/`: `Booking` aggregate (header), `BookingItem`, `BayReservation`, `ReservedSlot` (15-min), `BookingStatus` (Confirmed, Cancelled, Rescheduled…), `BookingErrors`.
  - Rules: BR-02 (one vehicle per retail booking), BR-06/BR-07 (vehicle eligibility, no overlapping appointment), BR-16 (no past dates); contiguous slots for service duration.
  - Migration `0002_BookingAggregate` with unique index on (BayId, SlotStart) to prevent double booking; rowversion on Booking.
  - Unit tests for every rule and error.
- **Agentic builds:**
  - `.claude/rules/controllers.md`, `features.md`, `ef-core.md`, `testing.md` (each with `paths:`).
  - `instructions/architecture.md`, `coding-standards.md`, `testing.md`, `skills.md` rewritten; new `api.md` and `validation-map.md` (rule id → check → evidence).
  - `.claude/settings.json`: Stop hook runs `scripts/verify.ps1`; `permissions.deny` Edit on `src/AlphaCarDetailing.Infrastructure/Persistence/Migrations/**`.
  - Root app `AGENTS.md` completed to ~75 lines (hard rules list from the hierarchy doc).
  - `scripts/instructions/validate-instructions.ps1` checks metadata, links and conflicts.
- **Lab:** `examples/ch06-instructions/` – resolve which instructions load for an edit in `Controllers/`; conflict cases.
- **Done when:** `/memory` shows path rules loading on matching files (check once on Windows); a prohibited dependency fails arch tests; validator exits non-zero on a broken fixture.

#### Ch 07 · Skills · App M1 (UC-01.01, UC-01.02 done) · Tag `companion/ch07`

- **App builds:**
  - **UC-01.01 Create individual booking** – reference slice `Features/Bookings/CreateBooking/`. `POST /api/v1/bookings` with `Idempotency-Key` header. In one transaction: header, item, price snapshot, bay reservation, contiguous slots, status history, idempotency record. Returns 201 + Location. Errors: 400 validation, 404 unknown vehicle/service, 409 slot taken, 422 past date or closed station. (BR-02, BR-06, BR-07, BR-16; AT-04, AT-12, AT-13.)
  - **UC-01.02 View booking** – `GET /api/v1/bookings/{id}`, `AsNoTracking`, projection to response (BR-26 own-booking scope via dev actor).
  - Migration `0003_Idempotency`.
  - `BookingsController` with `[ProducesResponseType]` for every status.
  - Tests: handler unit tests with FakeItEasy (success + each error); integration tests: success, identical retry returns original result, competing request for same slot gets 409 and leaves no partial records, 404, 422.
- **Agentic builds:**
  - 8 Skills rewritten to the new stack: `add-domain-behavior`, `add-domain-event`, `add-application-service` → renamed `add-feature-slice`, `create-api-endpoint` (controller), `add-ef-core-entity`, `write-unit-tests`, `write-integration-tests`, `validate-change`. Each: inputs, preconditions, steps, outputs, checks, stop conditions.
  - `skills/catalog.md`, `governance.md`, `skill-template.md`; `scripts/skills/validate-skills.ps1` strengthened.
  - `docs/agents/adding-a-feature.md` (step-by-step using CreateBooking), `docs/agents/domain-glossary.md`.
  - `docs/use-cases/UC-01.01-create-individual-booking.md`, `UC-01.02-view-booking.md` (acceptance → test matrix).
- **Lab:** `examples/ch07-skills/` – run `add-feature-slice` for GetBooking; a request needing an outbox is blocked because the prerequisite is missing.
- **Done when:** `verify-all` passes; HTTP smoke test (201, retry, 409) recorded against the tagged revision; tag `companion/ch07`.
- **Book text to update:** Booking create returns **Confirmed** with a reservation, not **Pending**; controllers instead of `MapPost`.

---

### Part II — Repository Intelligence (Book M1)

#### Ch 08 · Prompts · App M1 complete

- **App builds:**
  - **UC-01.03 Cancel or reschedule** via task Prompt `ACD-BOOK-003`. `POST /api/v1/bookings/{id}/items/{itemId}/cancellations` (204) and `/reschedules` (200). Reschedule keeps the old slot if the new one fails. (BR-19, BR-27.)
  - Tests: cancel releases slots; double cancel → 409; reschedule into a taken slot → 409 and original slot kept.
- **Agentic builds:**
  - `prompts/tasks/booking/ACD-BOOK-001-create-individual-booking.md` (retro record of Ch 07, in the start-guide header format).
  - `prompts/tasks/booking/ACD-BOOK-003-cancel-reschedule.md` (used for the real change).
  - `prompts/tasks/booking/ACD-BOOK-042-add-corporate-fleet-booking.md` + `ACD-BOOK-042/` supporting pack (API, domain, persistence, tests, review, PR). Status: **blocked** until UC-03/UC-04 exist (Ch 14).
  - `prompts/tasks/booking/ACD-BASE-001-verify-booking-contract.md` (runnable today).
  - `templates/prompt-template.md` updated with requirement-id, stop-condition and evidence fields.
- **Lab:** `examples/ch08-prompts/` – fixtures valid/ambiguous/missing-prerequisite; `verify-prompt-fixtures.ps1`; 0/1/50/51 vehicle boundary expectations.
- **Done when:** UC-01.03 tests pass; ACD-BOOK-042 verifier reports the missing prerequisites by name.

#### Ch 09 · Roles · App M2 starts

- **App builds:**
  - **UC-02.01 Manage service package and price versions** (`catalog` schema): `POST /api/v1/services`, `/services/{id}/versions`, `/services/{id}/prices`. Effective-dated, non-overlapping prices (BR-14, CAP-04). Delivered through a manual Lead → Developer → Reviewer handoff.
  - Tests: version overlap → 409; past-effective edit → 422; booking uses the price version valid at booking time.
- **Agentic builds:**
  - `harness/roles/`: `lead.md`, `developer.md`, `reviewer.md`, `validator.md`, `evaluator.md`, `security.md`, `human-approver.md` (responsibility, authority, inputs, outputs, may-not list).
  - `prompts/roles/*.md`: one invocation Prompt per role.
  - `harness/schemas/handoff.schema.json` and three sample handoffs for UC-02.01 in `examples/ch09-roles/`.
- **Lab:** pass a Lead plan to the Developer; detect a Reviewer trying to approve a merge.
- **Done when:** UC-02.01 tests pass; the invalid handoff fixture fails schema validation.

#### Ch 10 · Steering Notes · App M2

- **App builds:**
  - **UC-02.02 Configure service station** (`station` schema): `POST /api/v1/stations`, `PUT /stations/{id}/hours`, `PUT /stations/{id}/bays/{bayId}`, `PUT /stations/{id}/services/{serviceId}` (CAP-01, CAP-05).
  - Tests: closed-hours booking now uses configured hours (UC-01.01 regression stays green).
- **Agentic builds:**
  - `alpha-car-detailing/steering/active/2027-Q1-fleet-booking.md`: mission, priorities (finish M2–M5), out of scope (billing, payments), owner, expiry date.
  - `steering/templates/active-note.md`, `proposed-update.md`; `steering/README.md`.
  - `harness/search/steering-note.md` and `proposed-steering-update.md` rewritten for the app (they still describe Ch 1 editorial work).
  - App `AGENTS.md` gains one line: "Read `steering/active/` before planning."
- **Lab:** expired, conflicting and owner-less notes block the lab.
- **Done when:** steering checker passes on the active note and fails on the 3 bad fixtures.

#### Ch 11 · Knowledge Sources · App M2 complete · Tag `companion/ch11`

- **App builds:**
  - **UC-02.03 Discover station services and availability**: `GET /api/v1/stations/{id}/services`, `GET /stations/{id}/availability?serviceId&date&vehicleType` (CAP-07). Booking re-checks availability at commit.
  - Tests: availability excludes reserved slots; concurrent booking after an availability read still gets 409.
- **Agentic builds:**
  - `alpha-car-detailing/knowledge/sources.yaml`: each source (requirements doc + revision, ADRs, use-case specs) with owner, authority, freshness, scope.
  - `knowledge/ACD-FLEET-284-manifest.md` (recurring fleet bookings, cites requirement sections).
  - `docs/use-cases/UC-01.03`, `UC-02.01–03` specs.
- **Lab:** cite the approved source for BR-14; flag a stale citation.
- **Done when:** `verify-all` passes; tag `companion/ch11`.

---

### Part III — Harness Engineering (Book M2)

#### Ch 12 · What Is a Harness? · App M3 starts

- **App builds:**
  - **UC-03.03 Register individual customer**: `POST /api/v1/individual-accounts` (`customer` schema). Replaces seed-only customer path for new customers; seed stays for tests.
  - **UC-03.01 Register and activate corporate account**: `POST /api/v1/corporate-accounts`, `/corporate-accounts/{id}/activations` (BR-05).
  - Both delivered by the first Harness run.
- **Agentic builds:**
  - `harness/run.ps1` v0: reads a task Prompt, runs plan → implement (manual or Claude) → `verify.ps1` → summary; writes `harness/runs/<run-id>/` (gitignored).
  - `harness/README.md` rewritten (no longer placeholders).
  - Bounded retry (max 2) on failed checks; failure stops the run with evidence.
- **Lab:** `examples/ch12-harness/` – passing run produces an evidence bundle; a forced failing test stops it.
- **Done when:** both use cases pass; one recorded passing run and one recorded failed run exist.

#### Ch 13 · Harness Architecture · App M3 complete

- **App builds:**
  - **UC-03.02 Manage corporate users and account status**: `PUT /api/v1/accounts/{id}/members/{personId}`, `PATCH /accounts/{id}/status` (BR-26). Suspended account cannot book (UC-01.01 regression test added).
- **Agentic builds:**
  - `harness/schemas/run-manifest.schema.json` (task id, run id, input and repo revisions, stages, results, artifacts).
  - `harness/stages.md`: intake → plan → implement → review → validate → evaluate → decide.
  - Runner writes a manifest per run; a Developer result cannot satisfy a gate.
- **Lab:** trace one run id across all stages.
- **Done when:** manifest validates against schema for the UC-03.02 run.

#### Ch 14 · Lead Agent · App M4

- **App builds:**
  - **UC-04.01 Register vehicle**: `POST /api/v1/accounts/{id}/vehicles`, normalized registration uniqueness (BR-05, BR-07).
  - **UC-04.02 Maintain fleet and eligibility**: `POST /accounts/{id}/fleets`, `PATCH /accounts/{id}/vehicles/{vehicleId}`, `POST /accounts/{id}/vehicle-imports`. Effective dates; upcoming-booking impact.
- **Agentic builds:**
  - Lead stage live in the runner: produces `plan.md` citing sources, Skills, affected files, risks, checks, handoffs.
  - Lead produces the plan for **ACD-BOOK-042** (UC-05.01); its prerequisites are now met, status moves from blocked to ready.
  - `harness/gates/plan-gate.md`: plan rejected if a required source is missing.
- **Lab:** reject a plan that skips the 51-vehicle boundary.
- **Done when:** UC-04 tests pass; ACD-BOOK-042 plan accepted by a human.

#### Ch 15 · Developer Agent · App M5 (UC-05.01)

- **App builds:**
  - **UC-05.01 Submit bulk corporate fleet booking**: `POST /api/v1/fleet-bookings`, 1–50 distinct vehicles, all-or-nothing allocation, idempotency, account derived from actor (BR-01, BR-03, BR-04, BR-28).
  - Booking stores ids and snapshots only; no Customer/Fleet tables copied into `booking`.
  - Tests: 1, 50 and 51 vehicles; duplicate vehicle → 400; one unavailable vehicle → whole request 409 with no records; idempotent retry.
- **Agentic builds:**
  - Developer stage live; implementation record lists exactly what ran.
  - Skill `add-feature-slice` gains a "multi-aggregate transaction" section.
- **Lab:** accepted and denied requests shown by tests.
- **Done when:** focused diff, all UC-05.01 tests green.
- **Book text to update:** endpoint and event names across Ch 15–17 standardised to `POST /api/v1/fleet-bookings` and `FleetBookingConfirmed`.

#### Ch 16 · Reviewer Agent

- **App builds:** fixes from review findings on the UC-05.01 diff (for example missing index on `BookingItem.VehicleId`, N+1 in eligibility check).
- **Agentic builds:**
  - Reviewer stage live; `harness/gates/review-gate.md`; finding format (location, severity, evidence, disposition).
  - `harness/schemas/review-finding.schema.json`.
- **Lab:** submit a finding, trace the fix to its follow-up diff.
- **Done when:** every finding has a disposition; follow-up diff passes.

#### Ch 17 · Validator Agent

- **App builds:**
  - OpenAPI document checked in (`docs/contracts/openapi/v1.json`) and diffed on each run.
  - Migration safety check: `dotnet ef migrations script` scanned for drops/renames.
- **Agentic builds:**
  - Validator stage: build, format, unit, arch, integration, OpenAPI diff, migration check, config check. Results recorded per check with applicability.
  - `harness/gates/validation-gate.md`. Revision mismatch blocks delivery.
- **Lab:** a failed or missing check blocks the run.
- **Done when:** run manifest shows every check with an actual exit code.

#### Ch 18 · Evaluator Agent

- **App builds:** acceptance gaps found by evaluation closed (for example single-vehicle compatibility through the fleet route).
- **Agentic builds:**
  - `harness/rubrics/UC-05.01-fleet-booking.md`: fleet membership, active status, authorization, max size, event outcome, single-vehicle compatibility.
  - Evaluator stage compares rubric with Validator report.
- **Lab:** explain each unmet criterion with evidence.
- **Done when:** rubric fully met for UC-05.01.

#### Ch 19 · Population · App M6

- **App builds (as dependent work items):**
  - **UC-06.01 Validate account, agreement and service eligibility** (BR-05, BR-13, BR-14).
  - **UC-06.02 Reserve, consume and release entitlement** (BR-08, BR-09) with seeded contract policy.
  - **UC-06.03 Enforce corporate credit and idempotency** (BR-10, BR-16).
  - Concurrency tests: two parallel requests for the last entitlement; only one succeeds.
- **Agentic builds:**
  - `harness/population/`: work-item store, atomic claim, dependencies, bounded retries; `goals/GOAL-M6.json`.
  - Book's GOAL-1042 (inspection) kept as a fixture, because inspection code arrives at Ch 32.
- **Lab:** two claim attempts → one claim; blocked dependent item; exhausted retry.
- **Done when:** M6 tests pass; population log shows ordered completion.

#### Ch 20 · Metrics · App M7 starts

- **App builds:** **UC-07.01 Publish capacity calendar**: `PUT /api/v1/stations/{id}/capacity-calendar/{date}` (CAP-01, CAP-05, CAP-09).
- **Agentic builds:** `harness/metrics/definitions.md` (success rate, latency, rework, gate failures, cost); `harness/metrics/report.ps1` reads run manifests.
- **Lab:** recalculate a rate from seed records and name its denominator.
- **Done when:** report reproduces from checked-in sample runs.

#### Ch 20.2 · Scratchpad and Run Workspace · App M7

- **App builds:** **UC-07.02 Allocate and release capacity safely** (BR-04, CAP-04, CAP-06). Allocator extracted into Domain and used by create, cancel, reschedule and fleet booking in one transaction. Five-simultaneous-cars baseline test.
- **Agentic builds:** `harness/scratchpad/README.md`; run workspace `runs/<id>/scratchpad/` with plan, handoffs, evidence; resume checks revision and input hashes.
- **Lab:** pause after implement, resume; a changed revision invalidates saved state.
- **Done when:** resumed run completes; invalidated run refuses to resume.

#### Ch 21 · Enterprise Harness Patterns · App M7 complete · Tag `companion/ch21`

- **App builds:** **UC-07.03 Handle disruption and overruns**: `POST /api/v1/stations/{id}/disruptions`, `GET /disruptions/{id}/impacted-appointments`, `POST /disruptions/{id}/resolutions` (CAP-08, CAP-10).
- **Agentic builds:** `harness/profiles/booking.yaml`, `fleet.yaml`, `billing.yaml` (checks and permissions per profile; fleet and billing are fixtures until those modules exist); worker isolation notes.
- **Lab:** replay two profiles; see which checks each selects.
- **Done when:** `verify-all` passes; tag `companion/ch21`.

---

### Part IV — Claude Engineering (Book M3)

#### Ch 22 · CLAUDE.md · Phase 2 (Minimal APIs) begins

- **App builds:**
  - Phase 2: read-only catalog/station endpoints (UC-02.03) move to Minimal APIs in `Api/Endpoints/StationEndpoints.cs`, using `result.ToHttpResult()`. Integration tests unchanged and still green; old controller actions deleted.
- **Agentic builds:**
  - Full audit of every `CLAUDE.md`/`AGENTS.md` pair; delete lines that never changed behaviour.
  - `.claude/rules/minimal-apis.md`; `roadmap-phases.md` and root "Current phase" block updated **in the same PR**.
  - `docs/agents/user-level-claude.md`: what belongs in `~/.claude/CLAUDE.md` (not in repo).
  - Check `/memory` output and run the prompt audit for conflicting instructions.
- **Lab:** identify which guidance applies to an edit in `Endpoints/`; flag a scope conflict.
- **Done when:** status codes identical between old controller and new endpoint (same tests).

#### Ch 23 · Claude Skills · App M5 complete

- **App builds:** **UC-05.02 View and amend fleet booking** – reuses UC-01.02/01.03 routes with fleet scope; cancellation reason recorded; single cancellation event recorded in aggregate (BR-19, BR-27).
- **Agentic builds:**
  - `alpha-car-detailing/.claude/skills/<name>/SKILL.md` thin wrappers (frontmatter `name`, `description`) pointing to `skills/<name>/SKILL.md`.
  - New Skill `add-application-command` (used for fleet cancellation).
- **Lab:** invoke the Skill for fleet cancellation; verify reason, single event and tests.
- **Done when:** UC-05.02 tests pass; Claude lists the Skills.

#### Ch 24 · Claude Commands · Phase 3 (dispatcher)

- **App builds:**
  - In-house CQRS dispatcher in Application: `ICommand<T>`, `IQuery<T>`, `ICommandHandler<,>`, `IQueryHandler<,>`, `IDispatcher`; decorators for validation and logging. ADR 0006 (amends ADR 0002). **No MediatR.**
  - Controllers and endpoints switch from injected handlers to `IDispatcher`. Arch test: every handler implements one of the interfaces.
- **Agentic builds:**
  - `.claude/commands/discover.md`, `plan.md`, `implement.md`, `review.md`, `validate.md`, `evaluate.md`, `test.md`, `fix.md`, `goal.md`; each calls the shared Harness procedure.
  - Application folder `AGENTS.md` phase note updated; `features.md` rule updated.
- **Lab:** trace `/implement` to its procedure, artifact and exit status.
- **Done when:** all previous tests green with the dispatcher; commands produce manifests.

#### Ch 25 · Claude Memory · App M13 prerequisite

- **App builds:**
  - Outbox table `booking.OutboxMessages`; `BookingConfirmed`, `BookingCancelled`, `FleetBookingConfirmed` integration events written in the same transaction as the booking. No publisher yet.
  - Integration test: confirmed booking writes exactly one outbox row; rollback writes none.
- **Agentic builds:**
  - Memory policy in `docs/agents/memory.md`: what goes in `CLAUDE.md`, auto memory, `CLAUDE.local.md`, scratchpad, Harness memory.
  - Stale-advice fixture ("call Notifications synchronously") corrected against the outbox ADR 0007.
- **Lab:** identify the contradiction, cite current source, save a correction proposal.
- **Done when:** outbox tests pass; correction proposal saved.

#### Ch 26 · Tool Calling

- **App builds:** idempotency hardening for UC-06.03: duplicate retry under load returns the original result; tests for key reuse with a different payload → 422.
- **Agentic builds:**
  - `alpha-car-detailing/.mcp.json` (repository-scoped tool server or script adapter exposing named `build`, `test`, `migrations-script` operations only).
  - `.claude/settings.json` permissions: allow listed scripts; deny `git push`, secrets, prod connection strings.
  - Tool audit records correlated with run ids.
- **Lab:** permitted check runs; out-of-scope command rejected and logged.
- **Done when:** tool audit log shows both outcomes.

#### Ch 27 · Planning Mode

- **App builds:** none (read-only chapter). Produces the plan for App M10.
- **Agentic builds:** `docs/plans/ACD-FLEET-028-monthly-allowance-plan.md` produced in plan mode; `.claude/rules/planning.md` (plan format: scope, risks, assumptions, tasks, checks).
- **Lab:** compare plan with rubric; confirm `git status` unchanged.
- **Done when:** plan approved.

#### Ch 28 · Enterprise Workflows · App M10 · Tag `companion/ch28`

- **App builds:**
  - **UC-10.01 Create, approve and renew corporate agreement**: `POST /api/v1/contracts`, `/contracts/{id}/approvals`, `/contracts/{id}/renewals` (`contract` schema; BR-05, BR-13, BR-30).
  - **UC-10.02 Calculate and snapshot price**: `POST /api/v1/booking-quotes`; booking stores price/duration snapshot (BR-14, BR-15, BR-27).
  - Monthly allowance (ACD-FLEET-028) enforced through UC-06.02 using real agreements instead of seeded policy.
- **Agentic builds:** full workflow run: plan → implement → review → gates → evaluate → PR artifact; `docs/ai-development/enterprise-workflow.md`.
- **Lab:** resume from saved state; trace authorization, idempotency, concurrency and events to the accepted result.
- **Done when:** PR artifact generated with linked evidence; tag `companion/ch28`.

---

### Part V — Enterprise AI Governance (Book M4)

#### Ch 29 · AI Governance · App M8 starts

- **App builds:** **UC-08.02 Authorize resource action and manage role grants** – data model and handlers for role grants with scope, expiry and revocation (`security` schema; BR-17, BR-26): `POST /api/v1/role-grants`, `DELETE /role-grants/{id}`. Still behind the dev actor.
- **Agentic builds:** `governance/ownership.md` (owner per asset: instructions, Skills, Prompts, roles), `governance/approval-matrix.md`, `CODEOWNERS` extended to agent files.
- **Lab:** authorized vs revoked delegation fixtures.
- **Done when:** grant tests pass; every governed file has an owner.

#### Ch 30 · Security · App M8 complete · Phase 4 (JWT)

- **App builds:**
  - **UC-08.01 Authenticate**: JWT bearer validation, policies per endpoint, resource-scope checks on every protected route (account, station). Dev actor removed from non-test builds.
  - Tests: 401 without token, 403 wrong account, 200 own resource, for every route.
- **Agentic builds:** `.claude/rules/auth.md`; `instructions/security.md`; `roadmap-phases.md` → Phase 4; settings deny reading `appsettings.*.json` secrets and `.env`.
- **Lab:** unauthorized request denied; evidence has no sensitive data.
- **Done when:** a test exists for 401/403 on every protected endpoint.
- **Book text to update:** ".NET 10 application" in the security hands-on.

#### Ch 31 · Human Approval · App M9 starts

- **App builds:** **UC-09.01 Check in** (`POST /api/v1/check-ins`; BR-21, BR-29) and **UC-09.02 Assign and perform work** (`/work-orders/{id}/assignments`, `/starts`, `/tasks/{taskId}`; BR-22) in `ops` schema.
- **Agentic builds:** approval records bound to revision and scope (`governance/approvals/`); migration-impact approval required before the `ops` migration is merged.
- **Lab:** missing, expired, revoked and revision-mismatched approvals block release.
- **Done when:** approval gate enforced in the runner.

#### Ch 32 · Audit Trails · App M9 complete

- **App builds:** **UC-09.03 Inspect, complete and release** (BR-11, BR-23, BR-24) and **UC-09.04 No-show or decline** (BR-20, BR-21). `security.AuditEvents` table; correlation id on every request.
- **Agentic builds:** `governance/audit/README.md`; runner emits audit events (task, run, authz, outcome, diff hash, checks, decision).
- **Lab:** reconstruct one timeline; duplicate ingestion keeps original event id.
- **Done when:** inspection-before-ReadyForDetailing rule tested (book's GOAL-1042 now real).

#### Ch 33 · Policies · App M11 starts

- **App builds:** **UC-11.01 Post charge and issue retail invoice** (`billing` schema; BR-11, BR-24). Charge posted once per completed item.
- **Agentic builds:** `governance/policies/*.yaml` (tool and data rules, versioned); policy check before tool calls; decision records rule version.
- **Lab:** restricted input denied; minimized input allowed.
- **Done when:** policy decisions appear in run manifests.

#### Ch 34 · Compliance · App M11 complete

- **App builds:** **UC-11.02 Consolidated corporate invoice** (BR-12, BR-24) and **UC-11.03 Credit note** (BR-24). Posted records immutable (DB-level check plus domain rule).
- **Agentic builds:** `governance/controls-manifest.md` mapping requirements → controls → gates → evidence → owner.
- **Lab:** a missing evidence item blocks release.
- **Done when:** manifest complete for M11.

#### Ch 35 · Productivity Metrics · App M12 starts · Tag `companion/ch35`

- **App builds:** **UC-12.01 Record and allocate payment** (`payment` schema), provider adapter is a fake only.
- **Agentic builds:** `harness/metrics/productivity.md`: time to accepted result, human rework, cost per accepted outcome (reads Ch 20 data).
- **Lab:** compute metrics with traceable denominators.
- **Done when:** tag `companion/ch35`.

---

### Part VI — Self-Learning AI Systems (Book M5)

#### Ch 36 · Static vs Adaptive Harnesses · App M12

- **App builds:** **UC-12.02 Approve and process refund** (BR-24).
- **Agentic builds:** `harness/proposals/` (adaptive path writes proposals only, never edits governed files); static vs adaptive replay of booking-limit runs.
- **Done when:** both runs keep all checks; adaptive run records a proposal with evidence.

#### Ch 37 · Harness Memory · App M12 complete

- **App builds:** **UC-12.03 Reconcile payments and refunds**.
- **Agentic builds:** `harness/memory/` store with provenance, scope, approval; entry for "duplicate bookings during retries" remediation.
- **Done when:** retrieval returns approved, in-scope entries only.

#### Ch 38 · Learning from Builds · App M14 starts

- **App builds:** **UC-14.01 Operations dashboard**: `GET /api/v1/reports/station-operations` (read projections, refresh timestamp, scope filters) as Minimal API + query handlers.
- **Agentic builds:** `harness/learning/builds/` normalizer grouping failures by signature; infra retry distinguished from code failure.
- **Done when:** candidate remediation traced to build evidence.

#### Ch 39 · Learning from Reviews · App M14 complete

- **App builds:** **UC-14.02 Finance and utilization reports**: `/reports/receivables`, `/reports/contract-utilization`.
- **Agentic builds:** `harness/learning/reviews/` with normalized findings, including a Clean Architecture dependency finding; recurrence counts.
- **Done when:** recommendation linked to resolved findings.

#### Ch 40 · Learning from Pull Requests

- **App builds:** remaining read endpoints migrated to Minimal APIs where PR history shows controller boilerplate drift; same integration tests.
- **Agentic builds:** `harness/learning/prs/` replay of fleet endpoint PRs; eligible-change denominator.
- **Done when:** PR timeline reconstructed.

#### Ch 41 · Skill Evolution

- **App builds:** outbox **publisher** background service (still in-process, writes to a log sink until Ch 50's broker); `FleetBookingConfirmed` contract file.
- **Agentic builds:** `skills/add-integration-event/SKILL.md` v1 → candidate v2 (transactional outbox steps); replay of prior misses; adoption decision record.
- **Done when:** candidate's validation results recorded; human decision made.

#### Ch 42 · Prompt Evolution

- **App builds:** none required; optional booking-limit refinements.
- **Agentic builds:** `prompts/tasks/booking/ACD-BOOK-042` v2 vs v1 comparison under the same rubric; held-out results.
- **Done when:** comparison report shows fidelity and evidence completeness per version.

#### Ch 43 · Instruction Evolution

- **App builds:** architecture tests per capability: a feature in `Features/Billing` may not touch `booking` schema DbSets directly (module boundary rule).
- **Agentic builds:** instruction change proposal for "no direct DB access across capability boundaries", routed to owner; precedence check.
- **Done when:** boundary test fails on a seeded violation; proposal approved or rejected with reason.

#### Ch 44 · Knowledge Graph

- **App builds:** `docs/contracts/events/*.json` (BookingConfirmed, BookingCancelled, FleetBookingConfirmed v1/v2 with optional `FleetAccountReference`), consumer declarations.
- **Agentic builds:** `harness/graph/` nodes (files, events, consumers, owners, checks) built from contracts and subscriptions.
- **Done when:** affected-consumer query for `FleetAccountReference` correct; stale edge reported.

#### Ch 45 · Autonomous Improvement Engine · Tag `companion/ch45`

- **App builds:** none new; event-change regressions covered by tests.
- **Agentic builds:** `harness/aie/` AIE-045 capstone: evidence bundle, candidate Skill revision, replay, approval bound to revision, activation, rollback.
- **Done when:** capstone reproduces from clean checkout; tag `companion/ch45`.

---

### Part VII — Alpha Car Detailing (Book M6, new)

#### Ch 46 · Business Domain

- **App builds:** requirements traceability matrix `docs/requirements/traceability.md`: every UC/BR/CAP/AT → test names → status. Gaps become issues.
- **Agentic builds:** `docs/agents/domain-glossary.md` completed; `docs/use-cases/` has one spec per implemented UC.
- **Done when:** every implemented UC has at least one passing acceptance test listed.

#### Ch 47 · Solution Architecture

- **App builds:** none new; diagram set (context map, C4 level 1–3, data ownership, booking flow) in `docs/architecture/`.
- **Agentic builds:** `docs/agents/architecture.md` updated from diagrams; ADR index.
- **Done when:** diagrams match code (spot-check by discovery script).

#### Ch 48 · Clean Architecture

- **App builds:** architecture test suite final: layers, module boundaries, naming, no EF in Domain, handlers sealed, no `DateTime.Now`.
- **Agentic builds:** folder `AGENTS.md` files trimmed to match tests.
- **Done when:** arch suite green; each rule has a failing fixture.
- **Book text to update:** SQLite and Booking-service project paths in the hands-on.

#### Ch 49 · Microservices

- **App builds:**
  - `src/Services/Notifications/` with `AlphaCarDetailing.Notifications.Worker`, `.Application`, `.Domain`, `.Infrastructure` (own schema `notification`, own DB login, own migrations).
  - Small shared primitives extracted to `src/BuildingBlocks/AlphaCarDetailing.BuildingBlocks` (Result, Error, ids) – Result mapper stays per host.
  - ADR 0008: Booking stays a modular monolith; why Notifications is separate.
- **Agentic builds:** `src/Services/Notifications/AGENTS.md` + `CLAUDE.md`; `harness/profiles/notifications.yaml`.
- **Done when:** both hosts build and test; no cross-service project references.
- **Book text to update:** SQLite and per-service DB statements; align with "one SQL Server, schema per owner" decision.

#### Ch 50 · Event-Driven Architecture · App M13

- **App builds:** **UC-13.01 Send booking and invoice communication** (BR-25) and **UC-13.02 Reminders and delivery failures**. Outbox publisher → broker (RabbitMQ or Azure Service Bus emulator via Testcontainers) → Notifications inbox with dedup. Booking unaffected by provider failure.
- **Agentic builds:** `skills/add-integration-event` adopted version used; `instructions/event-driven.md`.
- **Done when:** duplicate-event, retry and provider-down tests pass.

#### Ch 51 · Security

- **App builds:** rate limiting, payload limits, security headers, dependency scanning in CI, secret scanning, resource-scope test sweep across both services.
- **Agentic builds:** `instructions/security.md` final; security role prompt used in review.
- **Done when:** security gate green in CI.

#### Ch 52 · Observability

- **App builds:** OpenTelemetry traces, metrics and logs in both hosts; outbox age and reservation-age metrics; health checks for SQL Server and broker.
- **Agentic builds:** `docs/runbooks/*.md` (outbox stuck, overbooking alert); `.claude/rules/observability.md`.
- **Done when:** a trace spans API → outbox → Notifications.

#### Ch 53 · CI/CD

- **App builds:** pipeline: build, test (with SQL Server service container), migration bundle (`dotnet ef migrations bundle`), container images, deploy to a test environment.
- **Agentic builds:** Harness gates mirrored in CI; PR template references evidence.
- **Done when:** CI runs on root workflow and publishes artifacts.
- **Book text to update:** remove SQLite deployment assumptions.

#### Ch 54 · AI-Assisted Development · App M15 (optional)

- **App builds:** one optional capability delivered end to end by the Harness, chosen with you: **UC-15.02 Promotions** (recommended) or UC-15.01 loyalty / UC-15.03 capacity suggestions.
- **Agentic builds:** full run record from business request to merged PR; lessons fed into Skills/Prompts.
- **Done when:** the feature passes all gates and evaluation.

#### Ch 55 · Enterprise Harness Fleet · Tag `companion/ch55`

- **App builds:** none new.
- **Agentic builds:** `harness/fleet/registry.yaml` (Booking monolith, Notifications service, profiles, Skill versions); fleet status report finds a stale run and an unapproved Skill version.
- **Done when:** fleet report reproduces; tag `companion/ch55`.

---

## 6. Final structure (end of Chapter 55)

```text
C:\AIHandbook\
├── AGENTS.md  CLAUDE.md  .claude\rules\behavior.md
├── .github\ workflows\alpha-car-detailing-ci.yml  pull_request_template.md  copilot-instructions.md  CODEOWNERS
├── docs\plans\chapter-development-plan.md
├── governance\ ownership.md approval-matrix.md controls-manifest.md policies\ approvals\ audit\
├── harness\
│   ├── README.md run.ps1 stages.md
│   ├── roles\ (7 role contracts)        schemas\ (handoff, run-manifest, review-finding)
│   ├── gates\ rubrics\ population\ metrics\ scratchpad\ profiles\ tools\
│   ├── memory\ proposals\ learning\{builds,reviews,prs}\ graph\ aie\ fleet\
│   └── runs\ (gitignored)
├── prompts\ roles\*.md  tasks\booking\ACD-*.md  tasks\repository-discovery.md
├── skills\ (shared, cross-app Skills)
├── examples\ch01-… ch55-… (one lab per chapter)
└── alpha-car-detailing\
    ├── AGENTS.md CLAUDE.md CLAUDE.local.md.example AlphaCarDetailing.slnx …
    ├── .claude\ settings.json  rules\ (behavior, results-and-errors, controllers, minimal-apis,
    │            features, ef-core, testing, auth, planning, observability)
    │            skills\ (wrappers)  commands\ (9 commands)
    ├── .mcp.json
    ├── src\
    │   ├── AlphaCarDetailing.Domain\         Common\ Shared\ Bookings\ Catalog\ Stations\ Customers\
    │   │                                     Fleet\ Contracts\ Operations\ Billing\ Payments\ Security\
    │   ├── AlphaCarDetailing.Application\    Abstractions\ Messaging\ (dispatcher) Features\<Capability>\<UseCase>\
    │   ├── AlphaCarDetailing.Infrastructure\ Persistence\ (schemas, configs, migrations, outbox) Identity\ Messaging\
    │   ├── AlphaCarDetailing.Api\            Controllers\ Endpoints\ Http\ Auth\
    │   ├── BuildingBlocks\AlphaCarDetailing.BuildingBlocks\
    │   └── Services\Notifications\AlphaCarDetailing.Notifications.{Worker,Application,Domain,Infrastructure}\
    ├── tests\ UnitTests\ IntegrationTests\ ArchitectureTests\ Notifications.*Tests\
    ├── docs\ adr\ agents\ ai-development\ architecture\ contracts\{openapi,events}\ plans\
    │         repository-discovery\ requirements\ runbooks\ use-cases\
    ├── instructions\ skills\ steering\ knowledge\ scripts\
```

---

## 7. Use case → chapter index

| Use case | Chapter | Use case | Chapter |
|---|---|---|---|
| UC-01.01 Create individual booking | 07 | UC-08.01 Authenticate | 30 |
| UC-01.02 View booking | 07 | UC-08.02 Authorize, role grants | 29 |
| UC-01.03 Cancel or reschedule | 08 | UC-09.01 Check in | 31 |
| UC-02.01 Packages and price versions | 09 | UC-09.02 Assign and perform work | 31 |
| UC-02.02 Configure station | 10 | UC-09.03 Inspect, complete, release | 32 |
| UC-02.03 Discover availability | 11 | UC-09.04 No-show or decline | 32 |
| UC-03.01 Corporate account | 12 | UC-10.01 Corporate agreement | 28 |
| UC-03.02 Members and status | 13 | UC-10.02 Price snapshot | 28 |
| UC-03.03 Individual customer | 12 | UC-11.01 Retail invoice | 33 |
| UC-04.01 Register vehicle | 14 | UC-11.02 Consolidated invoice | 34 |
| UC-04.02 Fleet eligibility | 14 | UC-11.03 Credit note | 34 |
| UC-05.01 Bulk fleet booking | 15–18 | UC-12.01 Payment | 35 |
| UC-05.02 View/amend fleet booking | 23 | UC-12.02 Refund | 36 |
| UC-06.01 Eligibility | 19 | UC-12.03 Reconcile | 37 |
| UC-06.02 Entitlement | 19 (real agreements at 28) | UC-13.01 Communications | 50 |
| UC-06.03 Credit and idempotency | 19 (hardened at 26) | UC-13.02 Reminders and retries | 50 |
| UC-07.01 Capacity calendar | 20 | UC-14.01 Ops dashboard | 38 |
| UC-07.02 Allocate and release | 20.2 | UC-14.02 Finance reports | 39 |
| UC-07.03 Disruption | 21 | UC-15.0x Optional | 54 |

---

## 8. Book text that needs updating (summary)

| Topic | Chapters affected | Change |
|---|---|---|
| .NET 10 → .NET 11 | 03, 04, 06, 12, 13, 20–26, 28, 30–44, 51–55 | Version text and `global.json` examples |
| SQLite → SQL Server + migrations | 48–50, 52–55 | Provider, `EnsureCreated`, local setup, per-service DB statements |
| `AlphaCarDetailing.Booking.*` project paths (162 refs) | 19 chapters | `AlphaCarDetailing.{Api,Application,Domain,Infrastructure}` if D1 is accepted |
| Minimal API code samples (`MapPost`) | 22, 23, 38, 41 | Controllers first; Minimal APIs shown as Phase 2 |
| `DomainException` → 400 | 02, 04, 07 | Result + ErrorType + mapper |
| Booking created as **Pending** | 01, 05, 07 | UC-01.01 creates a **Confirmed** booking with reservation |
| Endpoint and event names (Ch 15–17 differ) | 15–17 | `POST /api/v1/fleet-bookings`, `FleetBookingConfirmed` |
| Prompt path `prompts/booking/` | 08 | `prompts/tasks/booking/` |
| CI workflow location | 04, 53 | Root `.github/workflows/` |

---

## 9. Per-chapter working loop

For every chapter, in this order:

1. Read the chapter, its outline in `planning/`, and the use-case section in the requirements.
2. Write or update the task Prompt (`prompts/tasks/...`) with UC/BR/AT ids and stop conditions.
3. Plan (plan mode from Ch 27; earlier, a short written plan) and get your approval.
4. Implement with the named Skill; tests come with the behaviour.
5. Run `verify-all`; record the completion record (Ch 02) or run manifest (Ch 13+).
6. Review, then evaluate against the use-case acceptance criteria.
7. Commit one focused change per use case; update `CHANGELOG.md`, the chapter tracker, and tag where the plan says.
8. Update the chapter's lab README and the "Book text to update" items.
