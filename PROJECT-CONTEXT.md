# AIHandbook project handoff for LLMs

Read this first when opening a fresh session in `C:\AIHandbook`. Check the [delivery snapshot](ROADMAP.md#delivery-snapshot) for progress and the [README](README.md) for the full document index.

## What the repository delivers

The Enterprise AI Engineering Handbook teaches engineering teams how to give coding agents repository context, constrain a task, evaluate the change and use evidence to improve future work. Claude Code is the primary worked example. Copilot and Codex provide comparisons. The durable deliverable is a workflow a reader can repeat with a real application.

Alpha Car Detailing is that application. A nationwide operator serves walk-ins and organizations with fleets. A booking connects a customer account and vehicle to a station, a service package, a price and a staffed time interval. The first demonstration is an individual appointment. Fleet workflows, service execution and billing come later. A reader should eventually be able to reproduce the starting state, inspect the agent's instructions and diff, run the checks and explain the acceptance decision.

## Choose the right plan

| Question | Read first | How to use it |
|---|---|---|
| What should a chapter teach? | [Contents](book/TABLE-OF-CONTENTS.md), [style guide](book/00-editorial-style-guide.md), matching chapter and outline under `planning/outliners/` | Check examples against the revision the chapter teaches. Distinguish historical exercises from current commands. |
| What must readers reproduce? | [Chapter-to-code plan](docs/plans/chapter-to-code-plan.md) | Use its chapter checklists and acceptance evidence. Its M0–M5 labels describe teaching milestones. |
| What does the business require? | [Business requirements](alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md) | Find the UC identifier, actor, rules and acceptance cases before proposing a change. |
| What should be built next? | [Alpha Phase 1 plan](planning/Alpha-Phase-1-Plan.md), [planning board](planning/task-board.json), [development guide](alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) | Alpha M0 means baseline and M1 means Booking. Both belong to Alpha Phase 1. The handbook places the reference system in Phase 7. |
| Which design applies? | [Architecture map](project-structure-and-architecture.md), [decisions](alpha-car-detailing/docs/adr/), [live solution](alpha-car-detailing/AlphaCarDetailing.slnx) | Use accepted decisions for intent and inspect source for actual behavior. The earlier SQLite implementation in the companion changelog predates the reset. |

## Current implementation

Start inside [alpha-car-detailing](alpha-car-detailing/) with [AGENTS.md](alpha-car-detailing/AGENTS.md) and the architecture, coding and testing rules under `instructions/`. Inspect `git status -sb` and `git log -1 --oneline` first. The snapshot at b243293 includes local changes to the solution, package versions, baseline script, ADRs and seed tool. Preserve them and check whether the next checkout contains them.

The .NET 10 solution has four Booking projects, three test projects and a seed console. The [API entry point](alpha-car-detailing/src/Booking/AlphaCarDetailing.Booking.Api/Program.cs) exposes `/health`. The domain has a vehicle registration value object. Application and Infrastructure currently contain project definitions. Unit, component and architecture tests cover registration, health and dependency boundaries. A successful health response proves the host starts. Booking behavior needs separate tests.

For a new operation, let the API map HTTP inputs and outcomes. A direct Application service coordinates the use case. Domain code owns business decisions. Infrastructure implements persistence and transaction boundaries. Keep the Domain independent of HTTP and storage. CQRS is deferred. Treat additional services, messaging and cloud deployment in architecture examples as future work.

## Trace one appointment through the planned system

1. **Create (UC-01.01).** The local trusted actor determines the account. For `POST /api/bookings`, accept one eligible vehicle, station, package and requested window. Recheck eligibility, price and availability inside the transaction. Return the booking number and interval.
2. **Protect capacity and retries.** Hold aligned 15-minute UTC slots for a bay, technician and vehicle. Commit the booking, item, price snapshot, reservation slots, history and saved response together. Scope keys by account and operation. Replay an identical request with the original result. Reject changed input under the same key. Two competing callers for the last slot must produce one winner.
3. **View (UC-01.02).** Resolve account scope on the server. Test a valid read and a second account attempting to read the same appointment.
4. **Amend (UC-01.03).** Check state and cutoff. Release capacity on cancellation and retain history. A same-day move within a station replaces the reservation. A date or station change creates a linked replacement booking. If the move fails, the original must still hold its slots.

Read [schema ownership](alpha-car-detailing/docs/adr/0003-phase-1-sql-server-and-schema-ownership.md) and [transaction rules](alpha-car-detailing/docs/adr/0004-atomic-booking-and-slot-reservations.md) before editing. The [SQL guide](alpha-car-detailing/database/README.md) maps the tables. Reference fixtures supply customers, vehicles and schedules. The operation writes Booking-owned records.

## Resume at checkpoint A

Run these PowerShell commands from the repository root to inspect and exercise the local baseline. The wrapper defaults to scaffolding when invoked without a mode.

```powershell
Set-Location .\alpha-car-detailing
dotnet --version
.\AlphaBaseline.cmd test
if ($LASTEXITCODE) { throw 'Baseline tests failed' }
dotnet run --project tools/SeedGenerator -- preview --date 2030-01-15 --seed 101 --count 2
```

For live validation, align the disposable database with the [generator path](alpha-car-detailing/tools/SeedGenerator/ProjectPaths.cs). The generator checks the attached MDF at `src/App_Data/alphadb.mdf`. The SQL guide uses a sample database name. Verify both point to the same file. Apply migration 001, run the empty-table verification, then rerun the migration. Run the generator with `apply` twice using identical explicit arguments and compare row counts and values. The default date changes with the clock.

Record the revision, local differences, commands, exit codes, test counts and database results. Run the read-only harness rehearsal and obtain checkpoint A acceptance before assigning creation. For later handoffs include the task ID, allowed files, acceptance tests, actual diff, unresolved failures and next decision. Keep credentials out of evidence. Update the [roadmap](ROADMAP.md) and the planning board when status changes.
