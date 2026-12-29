# Alpha Car Detailing commit history

## P1-19 · 2026-12-29 · Owner accepts checkpoint C

The owner approved `abfb661` after the [P1-18 review](../planning/checkpoint-c.md) recorded five passing checks and 28 passing tests without skips. This closes M1 and all 20 Phase 1 tasks. M0 remains accepted at A. Creation was accepted at B, and view, cancellation and rescheduling were accepted at C.

Updated the [working board](../planning/task-board.json), saved the [planner export](../planning/snapshots/phase-1-checkpoint-c.json) and selected [M2, Catalog and station configuration](../ROADMAP.md#next-milestone--m2--catalog-and-station-configuration). UC-02.01 is the first planned task. No M2 implementation started in this change.

## P1-18 Verify the Booking lifecycle and submit checkpoint C

Reviewed UC-01.02 and UC-01.03 against fb508f3. Candidate abfb661 passed all five harness steps and 28 tests with zero skips. See planning/checkpoint-c.md for the run ID, acceptance evidence and limits. P1-19 awaits the owner.

## P1-17 Cancel and reschedule scoped appointments in one transaction

Cutoff, staff scope, atomic release, same-day moves, linked replacements, quote approval, audit, rollback and replay implemented. Build passed without warnings. All 28 tests passed in the isolated LocalDB run.

## P1-16 Return account-scoped appointment snapshots and history

UC-01.02 GET returns historical item pricing, ordered reservations, changes and status history with identical 404 for foreign and missing IDs. Release and isolated LocalDB passed all 19 tests. See docs/appointment-lifecycle.md.

## P1-15 Record owner approval of checkpoint B

Owner accepted fb508f3 for B. Dispatch UC-01.02 then UC-01.03. Retain checkpoint C for owner review.

## P1-14 Verify UC-01.01 on SQL Server and submit checkpoint B

Reviewed the diff against checkpoint A. Clean fb508f3 passed all 18 tests and five harness checks in AlphaRun-6b70ec8a321a4ed0ac96ad3d70172bb3. See planning/checkpoint-b.md. P1-15 remains with the owner.

## P1-13 Create individual bookings atomically with replay and staffed slots

Development POST /api/bookings, direct service and SQL transaction implemented. Release and format passed. LocalDB verification passed 18 tests including 8 live booking scenarios. Example in alpha-car-detailing/docs/uc-01-01.md.

## P1-12 Map UC-01.01 to migration 001 and the checkpoint B matrix

Lead plan at alpha-car-detailing/docs/uc-01-01.md maps the approved contract to the transaction, owners, affected paths and SQL acceptance tests.

## P1-11 Record owner acceptance of checkpoint A

Owner accepted d52ee54 and released UC-01.01 against docs/booking-contract.md. Checkpoint B remains with the owner.

## P1-10 Record clean rehearsal and submit checkpoint A for review

Clean candidate d52ee54 passed run AlphaRun-63eaec8a5c82400db01fd9ade7aa320b. Five exit codes zero, eight tests passed, 74 inserts then zero. See ROADMAP.md for replay and evidence. P1-11 awaits the owner.

## P1-10 Preserve C# line endings and capture failed rehearsal exits

First clean checkout of a1c7948 exposed CRLF format errors. Pin LF for C# and collect separate stdout and stderr before replay.

## P1-20 Add atomic board updates and planner round-trip verification

Standalone Release console built. verify.ps1 listed 20 tasks, showed P1-05, updated a temporary board, preserved it on denied replacement and re-imported it with the planner JavaScript.

## P1-09 Add isolated revision validator and first dispatch brief

See harness/phase-one.md for bounded UC-01.01 dispatch, role assignments, isolated runner and exit-code evidence.

## P1-08 Align Booking guidance and validation commands

Both instructions and skills validators passed. Booking guidance links the SQL Server contract, current project paths and isolated test runner.

## P1-07 Exercise live SQL bootstrap and API tests in Windows PR checks

Release build and scripts/verify-booking.ps1 passed with isolated LocalDB, repeated migration and seed, and eight tests including health and architecture. Root Windows PR workflow added. Remote CI execution pending.

## P1-04 Verify Release build and formatting

Release build and full format verification passed after formatting SeedDatabase. Invalid baseline mode returned exit 1.

## P1-02 Specify trusted local actor and first booking contract

See alpha-car-detailing/docs/booking-contract.md for UC-01.01 fixtures, actor, outcomes and SQL ownership.

## 2026-12-13 — Model the Phase 1 Booking database

Added SQL Server migration 001 and its pre-booking verification script for individual booking, account-scoped retrieval, cancellation and rescheduling. Proposed ADRs 0003 and 0004 for schema ownership and atomic staffed-slot reservations. Updated the scaffold and its architecture test for the current .slnx solution. Release build and eight tests passed. Both SQL scripts passed syntax validation; live migration evidence is pending.

## 2026-12-13 — Flatten the Booking project layout

The four Booking layers now live in `src/Booking/` and their three test projects live in `tests/Booking/`. The solution folders, scaffold, test references, and handbook examples follow the same convention.

## 2026-12-12 — Prepare the .NET 10 Booking baseline

**Status at handoff:** Uncommitted working-tree changes. The old source tree was removed. The replacement projects will be created in this checkout when the developer runs `.\AlphaBaseline.cmd create` from `alpha-car-detailing`.

### Changes made

- Removed the legacy `src/` tree, including the shared domain building blocks, Booking layers, SQLite persistence code, and local SQLite database. The legacy test files remain available under `tests/`.
- Added `AlphaBaseline.cmd` as a single Windows entry point for creating the baseline, building it, running tests, starting the Booking API, and previewing seed data.
- Added Bogus `35.6.5` and Spectre.Console `0.50.0` to `Directory.Packages.props` for the seed generator.

### What the manual setup creates

- Four Booking projects under `src/Booking/` for API, Application, Domain, and Infrastructure. API and Application each have a `Features/Bookings/CreateBooking/` folder for UC-01.01. The API exposes `GET /health`.
- Three xUnit projects under `tests/Booking/` for domain unit tests, HTTP component tests, and architecture dependency checks. Setup updates `AlphaCarDetailing.slnx` to use these projects and removes the obsolete solution entries.
- A console project at `tools/AlphaCarDetailing.SeedGenerator/` that previews deterministic customer, vehicle, station, service, and staffing fixtures as JSON. SQL Server loading and the booking endpoint remain future work.
- A local, Git-ignored `.env` for the API environment, listening URL, and seed. The projects use the existing `global.json`, `Directory.Build.props`, `Directory.Packages.props`, `.editorconfig`, and `.gitignore`.

### Verification

In a disposable checkout copy, the script scaffolded all eight projects. All eight test cases passed: three unit cases, one API health check, and four architecture cases. The seed generator build and full-solution build remain unverified because NuGet was unreachable and the two generator packages were absent from the local cache.
