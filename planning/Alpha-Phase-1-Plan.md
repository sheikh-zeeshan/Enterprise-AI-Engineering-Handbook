# Alpha Car Detailing Phase 1 development plan

**First handoff:** You build a reproducible .NET 10 Booking skeleton, manually create the baseline SQL Server model and seed its reference data, and prove that the handbook harness can run a bounded task. The Developer Agent then implements the first business operation, `UC-01.01`, from that accepted revision. This gives the agent a working environment, known inputs, and a measurable outcome.

**Scope:** The development guide calls repository bootstrap **M0** and Booking foundation **M1**. This plan tracks both so you can start with an empty source tree. The first working appointment closes the create-booking checkpoint. Full M1 also includes viewing, cancelling, and rescheduling an appointment. Customer administration, corporate fleet booking, production identity, event publication, and other deployable services have their own milestones.

| Delivery checkpoint | What you can demonstrate |
|---|---|
| A. Manual baseline ready | From a clean checkout, restore and build, run meaningful scaffold tests, migrate one disposable SQL Server database, seed it twice, start the Booking API, and reproduce a harness validation run. |
| B. First booking accepted | The agent delivers `POST /api/bookings`. You book one seeded vehicle, replay the request, and demonstrate that a competing request cannot occupy the same capacity. |
| C. Phase 1 accepted | An authorized actor can view and amend an appointment. Release, replacement, history, and protection against cross-account access are verified on the accepted revision. |

## Current Phase 1 handoff — December 13, 2026

The legacy reset and .NET scaffolding are complete (P1-01 and P1-03). The solution contains four Booking layers, three xUnit projects, and SeedGenerator. The API exposes its health endpoint. All three business use cases still require implementation.

| Work item | Current evidence | Remaining work |
|---|---|---|
| P1-02, P1-05 | Versioned SQL Server DDL, a read-only baseline verification script and two proposed ADRs are available. | Review the contract and ADRs, apply revision 001 on a new development database, rerun it, and record the verification result. |
| P1-04, P1-06–08 | Release build and eight scaffold tests pass. SeedGenerator emits a deterministic JSON preview. | Finish repeatable build/format/failure checks, apply seed data twice, run SQL integration checks in CI, and align repository guidance. |
| P1-09–11 | The manual scaffold is available for a harness handoff. | Connect the runner, execute a recorded rehearsal and accept checkpoint A. |
| P1-12–15 | The create contract and acceptance matrix are documented. | Implement and prove UC-01.01, including concurrency, rollback and replay, then accept checkpoint B. |
| P1-16–19 | The schema supports account-scoped reads and linked appointment replacements. | Implement UC-01.02 and UC-01.03, verify all three against SQL Server, and accept checkpoint C. |
| P1-20 | ProjectTracker is a separate planning utility. | Build it independently of the Booking handoff. |

[Database setup and use-case mapping](../alpha-car-detailing/database/README.md) · [Schema ownership ADR](../alpha-car-detailing/docs/adr/0003-phase-1-sql-server-and-schema-ownership.md) · [Booking transactions ADR](../alpha-car-detailing/docs/adr/0004-atomic-booking-and-slot-reservations.md)

## Where to start

1. Use the [Booking project and vertical slice layout, section 4](../alpha-car-detailing/docs/architecture/project-structure-and-architecture.md#4-booking-project-and-vertical-slice-layout) for project names, feature folders and dependency direction. Its descriptions of the old SQLite scaffold and future services are historical and future context. For the rebuild, follow the Phase 1 SQL Server model and confirmed-booking behavior below.
2. Open the [baseline planner](Alpha-Baseline-Planner.html), choose **Import plan**, select [task-board.json](task-board.json), then open **Implementation**. This works before the first .NET project exists. Preserve existing browser edits with **Export plan** before importing.
3. Create the solution, then the SQL Server model and the seed generator. Run the baseline checks. Connect the harness and dispatch its read-only rehearsal (P1-10). After accepting checkpoint A, dispatch the first business slice (P1-12/P1-13).
4. Build ProjectTracker as a separate development utility on its own schedule. The browser and repository JSON already support tracking the bootstrap.

## Ownership and task board

**Manual** means you author, run, or approve the activity. You can use the .NET CLI, an IDE, ChatGPT, or an interactive coding assistant. **Agent** means the handbook harness assigns a task to a named role, runs it against an identified revision, and returns evidence. Running a build script yourself counts as Manual. The Validator invoking the same script under a recorded harness run counts as Agent.

Start each task at **To do**. The “Ready after” column describes dependencies. A missing prerequisite becomes **Blocked** when it prevents a scheduled task from proceeding. Each row describes the evidence needed to close it.

| ID | Mode and owner | Activity | Ready after | Completion evidence |
|---|---|---|---|---|
| P1-01 | Manual · You | Inventory and reset the legacy implementation | Start | Record the starting commit and working tree. Identify old source, tests, solution references and disposable local data. Preserve wanted changes and requirement coverage, perform your scoped reset, and record the diff. |
| P1-02 | Manual · You | Approve the first contract and database ownership | P1-01 | Record SQL Server local setup, schema owners, trusted actor, booking request and outcomes, and requirement-to-test examples. Confirm the first handoff covers UC-01.01. |
| P1-03 | Manual · You | Scaffold the solution with the .NET CLI | P1-02 | The solution lists Booking.Api, Application, Domain, Infrastructure, SeedGenerator, and the unit and integration test projects. Project references follow the layer rules below. |
| P1-04 | Manual · You | Establish build rules and repeatable checks | P1-03 | SDK and package versions resolve, Release restore/build/format checks pass from the documented directory, and a failing command returns a failing process exit code. |
| P1-05 | Manual · You | Create the baseline SQL Server model manually | P1-02, P1-04 | Check in the reviewed DDL or migration for the customer, catalog, station and minimum booking structures. Apply it to an empty database, record its revision, and verify keys, constraints and empty booking tables before seeding. |
| P1-06 | Manual · You | Build the deterministic seed console | P1-05 | Bogus and Spectre.Console generate the approved scenario. Dry run writes nothing. Two applications yield the same fixture IDs, counts, relationships, and time window. |
| P1-07 | Manual · You | Prove the scaffold and test pipeline | P1-04, P1-06 | A real API startup smoke test, a dependency-direction check, and a SQL Server migration/seed integration check execute locally. A PR workflow runs the applicable checks from the companion directory. Record counts and failed-check behavior. |
| P1-08 | Manual · You | Align repository instructions and activate relevant skills | P1-04, P1-06 | AGENTS.md, CLAUDE.md, build/test guide, and selected skills point to the recreated paths, SQL Server, and working commands. Both repository guidance validators pass. |
| P1-09 | Manual · You | Connect the minimum handbook harness and write the handoff | P1-07, P1-08 | Identify the actual runner and invocation. Provide a bounded prompt, role assignments, start revision, acceptance matrix, evidence location, and an isolated run workspace. |
| P1-10 | Agent · Validator | Run a read-only baseline rehearsal | P1-09 | The harness validates the scaffold at the specified revision and returns run ID, commands, exit codes, test counts, and artifact paths. Record an unavailable runner or database as a blocker. |
| P1-11 | Manual · You | Accept checkpoint A and release the first task | P1-10 | Reproduce setup from a clean checkout, inspect the rehearsal evidence, and record the approved baseline revision and UC-01.01 brief. |
| P1-12 | Agent · Lead | Plan UC-01.01 against the accepted revision | P1-11 | Return affected files, mapping to the approved booking schema, transaction and concurrency approach, and a test for each acceptance criterion. Escalate unresolved business or ownership decisions to you. |
| P1-13 | Agent · Developer | Implement create individual booking | P1-12 | Add domain rules, direct application service, mappings to the baseline tables, SQL Server persistence and HTTP endpoint. Supply focused tests, revision, and an example request using the manual fixtures. |
| P1-14 | Agent · Reviewer, Validator, Evaluator | Review and verify the first booking | P1-13 | Review the diff, run the acceptance matrix on SQL Server, and map criteria to results on one candidate revision. Route failures back to the Developer and rerun affected checks. |
| P1-15 | Manual · You | Accept checkpoint B | P1-14 | Inspect retry and capacity evidence, reproduce one confirmation, and accept or return the candidate. Record the accepted revision before opening the next use case. |
| P1-16 | Agent · Developer | Implement UC-01.02 view appointment | P1-15 | Deliver the scoped GET endpoint, ordered details and history. Tests prove correct price snapshot, no writes during reads, and no disclosure to another account. |
| P1-17 | Agent · Developer | Implement UC-01.03 cancel and reschedule | P1-16 | Deliver cancellation and rescheduling with cutoff, atomic release/replacement, linked history, and replay tests. Exercise a failed replacement that preserves the original reservation. |
| P1-18 | Agent · Reviewer, Validator, Evaluator | Verify the complete Booking foundation | P1-16, P1-17 | Review each change and run create, view, and amendment regression checks together on the final revision. Attach test results and any unresolved findings. |
| P1-19 | Manual · You | Accept checkpoint C and update project state | P1-18 | Review the final candidate, record disposition and accepted revision, update M0/M1 and the three use cases, export the planner snapshot, and select the next milestone. |
| P1-20 | Manual · You | Build the ProjectTracker console for the repository board | P1-03 | From the terminal, list tasks, show one task and update its status/evidence by ID. Save a planner-compatible JSON file, preserve unrelated records, and re-import it into the HTML planner. This utility can proceed independently of UC-01.01. |

## What to create manually

### .NET solution and build rules

Work from `C:\AIHandbook\alpha-car-detailing` so `global.json` selects the intended SDK. The existing pin allows a .NET 10 feature-band roll-forward. Keep the existing `.slnx` format for continuity. After your reset, run `dotnet --version` and use the following PowerShell scaffold sequence for missing projects in a clean target. Run the solution creation command only when recreating the solution itself.

```powershell
dotnet new sln -n AlphaCarDetailing --format slnx
$booking = 'src/Booking'
$tests = 'tests/Booking'
$name = 'AlphaCarDetailing.Booking'
dotnet new webapi -f net10.0 -n "$name.Api" -o "$booking/$name.Api" --no-openapi --no-restore
foreach ($layer in 'Domain', 'Application', 'Infrastructure') {
    dotnet new classlib -f net10.0 -n "$name.$layer" -o "$booking/$name.$layer" --no-restore
}
dotnet new console -f net10.0 -n AlphaCarDetailing.SeedGenerator -o tools/AlphaCarDetailing.SeedGenerator --no-restore
foreach ($suite in 'UnitTests', 'ComponentTests', 'ArchitectureTests') {
    dotnet new xunit -f net10.0 -n "$name.$suite" -o "$tests/$name.$suite" --no-restore
}
Get-ChildItem $booking, $tests, tools/AlphaCarDetailing.SeedGenerator -Recurse -Filter *.csproj |
    ForEach-Object { dotnet sln AlphaCarDetailing.slnx add $_.FullName }
dotnet sln AlphaCarDetailing.slnx list
```

Wire project references with `dotnet add <consumer.csproj> reference <dependency.csproj>`. Application references Domain. Infrastructure references Application and the Domain types it maps. API references Application and Infrastructure for composition. Domain tests reference Domain. Integration tests reference API and fixture setup as needed. The seed console can reuse Infrastructure's reference-data mappings. Keep EF Core and ASP.NET outside Domain. Use direct application services throughout Phase 1.

Review `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, and `global.json` against the generated projects. Retain nullable checks, analyzers, warnings as errors, and central package versions. Move template-generated package versions into the central file before restore. Select compatible EF Core SQL Server, migration tooling, test, Bogus, and Spectre.Console versions. Remove legacy SQLite dependencies after checking their callers. Document the local connection setting and keep machine credentials outside source control.

For **P1-04/P1-07**, publish one working local command sequence for restore, Release build, format verification, and tests. For example, use `dotnet restore AlphaCarDetailing.slnx`, `dotnet build AlphaCarDetailing.slnx -c Release --no-restore`, `dotnet format AlphaCarDetailing.slnx --verify-no-changes --no-restore`, and `dotnet test AlphaCarDetailing.slnx -c Release --no-build --logger trx`. Align the existing PowerShell wrappers with those commands and propagate native command failures. Put the active CI workflow under the **repository root** `.github/workflows/`, set its working directory to `alpha-car-detailing`, and provision a disposable SQL Server for relational checks. The current workflow file is nested inside the companion folder.

### Data and fixtures for the handoff

Use one SQL Server database. Keep provider-specific configuration in Infrastructure and version migrations. You design and apply both the reference tables and the minimum booking transaction tables. Save the exact versioned SQL or migration in the repository so tests and the harness can recreate the model on an empty database. Use one authoritative schema-change path. The Developer Agent maps to these tables and flags any necessary schema change for review.

| Owner | Minimum fixture or record | Proof |
|---|---|---|
| Customer | Active individual account, linked eligible vehicle, and a second account/vehicle for denial tests | A trusted local actor resolves to the intended account. An unrelated vehicle is rejected. |
| Catalog | Versioned service package with vehicle compatibility, service duration and effective retail price | A known fixture produces an exact duration, amount, and currency. |
| Station | Station time zone, opening hours, enabled service, identified compatible bays, qualified staff and shifts | The test clock produces a known free window. A second profile can exhaust staffed capacity. |
| Booking | You create the tables for header/item, price snapshot, history, slots, and account/operation-scoped request deduplication. Leave them empty for the first booking | A confirmation commits one consistent set. An injected failure leaves zero partial records. |

Give the seed console a documented noninteractive path for the harness. For example, define `--profile uc-01-01 --seed 101 --as-of <timestamp> --dry-run` and an explicit apply mode. Bogus supplies synthetic attributes. Stable fixture keys and upserts make reruns repeatable. Spectre.Console displays the selected target, counts and the fixture IDs a developer can use in a request. Restrict writes to the designated development/test database. Use a controlled clock in acceptance tests so a previously future appointment cannot silently become a past appointment. Record the exact migration, seed, and API startup commands after implementing them.

### Instructions, skills, and harness entry point

Reuse the existing companion `AGENTS.md` as the canonical entry point and keep `CLAUDE.md` as a pointer with any tool-specific instructions. Review the architecture, coding, testing, and skill instructions. Describe owner-write boundaries, the local identity fixture, direct application services, build and seed commands, and what evidence the Developer must return. Shared environments or real customer data require authentication and resource-scoped authorization before exposure.

Use the existing skills for adding domain behavior, an application service, an EF Core entity, an API endpoint, unit tests, integration tests, and validating a change. Update stale provider examples and paths where needed. Run `./scripts/instructions/validate-instructions.ps1` and `./scripts/skills/validate-skills.ps1`. These scripts check file presence and skill structure. The rehearsal checks whether a developer can actually follow them against the new baseline.

The companion `harness/README.md` currently describes a placeholder. During P1-09, connect the book harness you intend to use and record its real invocation. A minimal first run needs a task input, a Developer execution path, a Validator that invokes the repository checks, and a run record that survives failure. The same runner can perform the Lead, Reviewer and Evaluator roles in separate steps. If it is unavailable, continue independent Manual work, leave harness-dependent tasks blocked, and keep the last verified manual baseline revision.

## First Developer Agent handoff

Dispatch this brief **after checkpoint A**. Fill in the accepted revision, seed output, actual entry commands, and evidence location.

```text
Task P1-13 / UC-01.01. Start from <approved SHA> and the P1-12 plan.
Read AGENTS.md, the development start guide, the business requirements,
the accepted ADRs, and the attached acceptance matrix.
Use <migration command>, <seed command/profile>, and <fixture IDs>.
Implement POST /api/bookings for one eligible vehicle of the local actor.
Accept station, package, and requested window. Use an account- and
operation-scoped idempotency key. Return the booking number and interval.
Use a direct application service. Write only Booking-owned records.
Commit the booking, item, price snapshot, history, staffed reservation
slots, and deduplication result atomically. Preserve the approved fixtures.
Use the approved baseline tables. Limit edits to Booking projects, related tests, and
their use-case documentation. Escalate any required scope or schema change.
Run <validation commands>. Return candidate SHA, diff summary, commands,
exit codes, test counts, acceptance results, and evidence at <run path>.
```

## Acceptance tests and phase completion

| Check | Expected result | Checkpoint |
|---|---|---|
| Clean bootstrap and repeat seed | From an empty local database, apply migrations and seed twice. Counts, keys, and relationships remain stable. API starts and test discovery finds real tests. | A |
| Create a valid booking | HTTP 201, one confirmed header and item, correct retail price snapshot, booking number and assigned interval. The occupied contiguous 15-minute slots cover the service duration. | B · UC-01.01 |
| Reject ineligible requests | Past date, multiple vehicles, wrong account, incompatible service, closed station, or unavailable qualified staff produces the agreed rejection and zero partial writes. Return alternative times where available. | B · BR-02, BR-06, BR-07 |
| Retry or conflict | Same account, operation, key and payload returns the original result. Changed payload with the same key yields conflict and preserves the original. Exercise concurrent retries as well as sequential ones. | B · BR-16, AT-12, AT-13 |
| Compete for capacity | Two requests for the last staffed bay yield one confirmation. Six requests with five compatible staffed bays yield at most five. One vehicle cannot overlap across stations. | B · CAP-01, AT-04, AT-08 |
| Roll back a partial write | Inject failure after a booking write. No partial header, item, reservation, or successful deduplication result survives. A retry can complete. | B · UC-01.01 |
| View appointment | Authorized GET returns the correct snapshot and ordered history without changing state. Out-of-scope access follows the agreed non-disclosing response. | C · UC-01.02, BR-26 |
| Cancel and reschedule | Test the exact two-hour cutoff and either side, staff handling, repeated cancellation, reused released capacity, and failed replacement retaining original capacity. Check same-date atomic change and linked cross-date/station replacement, including historical price and status. | C · UC-01.03, BR-19, BR-27, AT-14, AT-27 |

Run SQL Server tests for relational constraints, transaction rollback, and competing requests. Use deterministic unit tests for domain rules and HTTP integration tests for the API contract. Carry forward any fixture gaps or unresolved amendment policy into Open decisions before dispatching the affected task.

## Manage progress in the baseline planner

Use `planning/task-board.json` as the working project record. Keep `planning/Alpha-Phase-1-Starter.json` as the reusable starting template. Include the working file in version control when you accept the initial plan. On a fresh planner, choose **Import plan** and load the working board. Import replaces the current browser plan. If you have existing notes, use **Export plan** first and add the relevant P1 rows to your current board, or load the starter in a separate browser profile. The snapshot retains the wider project catalog and zeroes the new baseline's progress.

| When | Who updates state | What to record |
|---|---|---|
| Work begins or stalls | You | In Implementation, set In progress or Blocked. Record the dependency, decision owner and next action. |
| A harness run ends | Harness returns evidence; you update the planner | Record task ID, run ID, candidate SHA, command results and evidence path. Mark individual Validation checks Passed or Failed. A skipped or unavailable check stays pending with a reason. |
| You accept a deliverable | You | Set the task to Done and record date and accepted SHA. Resolve related decisions with rationale. On rejection, retain failed evidence and reopen the task. |
| A checkpoint closes or scope changes | You | Update Development phases and Use cases & endpoints. Record added/deferred IDs, dependencies, and reason. Export the latest browser state, review the diff, and save the accepted export as `planning/task-board.json`. |

The planner saves edits in the current browser. A source commit alone does not change task status. Its dashboard percentage counts completed implementation tasks, so treat checkpoint acceptance and test evidence as the delivery measure. Its built-in agent brief is aimed at UC-01.01 and includes board context. Dispatch only the approved task and criteria. Prepare separate briefs for the later view and amendment work.

### ProjectTracker console (planned tooling)

Place the standalone console at `alpha-car-detailing/tools/AlphaCarDetailing.ProjectTracker/`. Its only data input is the repository planning JSON. SeedGenerator uses the application database. ProjectTracker can run from a terminal without SQL Server or the Booking API. The proposed first commands are `list`, `show P1-05`, and `set-status P1-05 --status Done --evidence <reference>`, with a board path option. Use the existing P1 task IDs and preserve the other planner records on writes. Test a status change on a copy, including a failed write that preserves the previous file.

Until that console is implemented, use the HTML planner. Import the current repository board before a browser editing session and export changes back to the working file when finished. After a CLI update, import the revised file to refresh the browser. Review the repository diff before committing to catch stale exports.

## Repository references

- [Development start guide and endpoint index](../alpha-car-detailing/DEVELOPMENT-START-GUIDE.md)
- [Business requirements, use cases and acceptance IDs](../alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md)
- [Repository instructions](../alpha-car-detailing/AGENTS.md) and [skill catalog](../alpha-car-detailing/skills/catalog.md)
- [Baseline planner](Alpha-Baseline-Planner.html) and [Phase 1 starter snapshot](Alpha-Phase-1-Starter.json)
