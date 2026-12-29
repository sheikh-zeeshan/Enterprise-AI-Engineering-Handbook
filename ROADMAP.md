# Roadmap

## Delivery snapshot

**Alpha Phase 1 is complete. All 20 implementation tasks are done.** The owner accepted `abfb661` at [checkpoint C](planning/checkpoint-c.md) on 2026-12-29. M0 and M1 are closed. [Accepted planner export](planning/snapshots/phase-1-checkpoint-c.json)

[planning/task-board.json](planning/task-board.json) is the sole progress record. Import it into the [planner](planning/Alpha-Baseline-Planner.html) and save updates back to this path. Counts use only the 20 equally weighted implementation tasks (type 1). Milestones and acceptance checks overlap those tasks.

### Alpha Phase 1 delivery plan

| Stage | Done / total | In progress | To do | Evidence and remaining acceptance work |
|---|---:|---:|---:|---|
| A · Manual baseline, P1-01–11 | 11/11 | 0 | 0 | Owner accepted `d52ee54` and the first contract. |
| B · Create, P1-12–15 | 4/4 | 0 | 0 | Owner accepted `fb508f3`. See [SQL evidence](planning/checkpoint-b.md). |
| C · Lifecycle, P1-16–19 | 4/4 | 0 | 0 | Owner accepted `abfb661` after [all 28 tests passed](planning/checkpoint-c.md). [View and amendment examples](alpha-car-detailing/docs/appointment-lifecycle.md). |
| Independent utility, P1-20 | 1/1 | 0 | 0 | [ProjectTracker](planning/Alpha-Phase-1-Plan.md#projecttracker-console) passed list, show, status, failed-write and planner import checks. |

**Checkpoint A detail.** The [Phase 1 plan](planning/Alpha-Phase-1-Plan.md) defines the demonstrations required at each checkpoint.

| Task | Board status | What exists and what closes the task |
|---|---|---|
| P1-01 and P1-03 | Done | Legacy reset and eight-project [solution](alpha-car-detailing/AlphaCarDetailing.slnx). The API serves a health check. |
| P1-02 | Done | [First handoff](alpha-car-detailing/docs/booking-contract.md) defines the trusted development actor, service boundaries, request and expected outcomes. |
| P1-04 | Done | Release restore, build and format passed after fixing SeedDatabase.cs. Invalid baseline mode returned 1. |
| P1-05 | Done | [Migration 001 and verifier](alpha-car-detailing/database/README.md) passed twice on empty LocalDB. All 26 tables verified. |
| P1-06 | Done | [SeedGenerator](alpha-car-detailing/tools/SeedGenerator/) preview left the database empty apart from migration history. Apply inserted 58 fixtures, then zero. Repeated runs preserved keys and values. |
| P1-07 | Done | Eight tests and [isolated LocalDB checks](alpha-car-detailing/scripts/verify-booking.ps1) passed locally. The [Windows workflow](.github/workflows/phase-one.yml) runs these checks on pull requests. Hosted execution remains unverified. |
| P1-08–09 | Done | Four instructions and eight skills validated. The [runner and role brief](harness/phase-one.md) define the evidence and first dispatch. |
| P1-10 | Done | Clean checkout passed all five checks. See the recorded replay below. |
| P1-11 | Done | Owner approved `d52ee54` for creation only. |

### Next milestone · M2 — Catalog and station configuration

M2 is selected and queued. Begin with the package and price versions that a station can offer. The [development guide](alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) assigns the work to Catalog and Station Operations.

| Order | Use case | What must pass |
|---|---|---|
| 1 | UC-02.01 · Manage packages and prices | New requests use the version effective on the service date. Existing appointments retain their price snapshots. Ineligible packages are rejected. |
| 2 | UC-02.02 · Configure a station | Publish hours, bays and available services. The default station exposes four standard bays and one detailing bay. Inactive stations reject new appointments. |
| 3 | UC-02.03 · Discover options | Return eligible services and available intervals for the vehicle and date. Exclude closed periods. Preview consumes no capacity. Booking rechecks the slots when confirming. |

Keep the checkpoint C regression suite green as configuration moves from fixtures to managed data. The [Phase 1 board](planning/task-board.json) contains the three M2 use cases with their endpoint lists.

### Verification evidence

**Checkpoint C accepted** · `abfb661` · [Lifecycle matrix](planning/checkpoint-c.md). All five local checks passed. The SQL suite covered creation, scoped reads, cancellation, atomic moves and linked replacements. All 28 tests passed with zero skips.

**Checkpoint B accepted** · `fb508f3` · [Full verification matrix](planning/checkpoint-b.md). All five local checks and 18 tests passed in a detached clone. Eight HTTP scenarios exercised individual booking against LocalDB.

**Checkpoint A candidate** · `d52ee54d03ff4f27ff6e72956ec8ac20b44ca209` · run `AlphaRun-63eaec8a5c82400db01fd9ade7aa320b`. The first rehearsal at `a1c7948` failed on CRLF conversion. The rerun used a detached clone with LF rules, and Git reported a clean tree after validation. Reproduce with the [harness](harness/phase-one.md) using `-Revision d52ee54`. The runner prints its temporary evidence directory. Each step has a numbered log and separate stderr file alongside commands.txt and revision.txt.

| Log | Local result | Exit |
|---|---|---:|
| step-0 | Release restore and build, zero warnings and errors | 0 |
| step-1 | Full solution format verification | 0 |
| step-2 | Four instruction checks passed | 0 |
| step-3 | Eight skills passed | 0 |
| step-4 | Isolated LocalDB, migration twice, preview, six linked vehicles, 74 inserts then zero, post-seed verification and instance deletion. Four architecture, one HTTP health and three unit tests passed. Zero skipped. | 0 |

The [original handoff](alpha-car-detailing/docs/booking-contract.md) defines creation. The [appointment guide](alpha-car-detailing/docs/appointment-lifecycle.md) covers viewing, cancelling and moving appointments.

#### Earlier baseline run

The original verification at `b243293` included local solution, package and generator changes. Commit `54d135a` captured these inputs. The following results describe that initial run.

- **Build and tests.** From `alpha-car-detailing` with SDK 10.0.405, `dotnet build AlphaCarDetailing.slnx -c Release -m:1` restored and built eight projects with zero warnings or errors. `AlphaBaseline.cmd test` passed 3 unit, 4 architecture and 1 API component test. The test host returned HTTP 200 and Healthy for `/health`.
- **Initial failure checks.** Invalid baseline mode returned 1. Three format diagnostics led to the P1-04 formatting fix. The root Windows workflow now supersedes the original companion-only checks.
- **Database.** On disposable SQL Server LocalDB 17.0.4025.3, applied [001](alpha-car-detailing/database/migrations/001-retail-booking.sql) twice. [Baseline verification](alpha-car-detailing/database/verify/001-baseline.sql) returned revision 1 and 26 tables on both runs with the same application timestamp. Verified 26 primary keys, 38 foreign keys, 25 checks, three active-slot indexes and empty Booking tables.
- **Fixtures.** Ran a temporary copy of the Release console against an isolated `src/App_Data/alphadb.mdf` with `preview` and `apply --date 2030-01-15 --seed 101 --count 2` using the same options for each run. Two account–vehicle links, a PKR 800 price and 20 staffed slots across five bays and five technicians covered 08:00–09:00 UTC. A further replay added zero rows. Full table snapshots matched and `DBCC CHECKCONSTRAINTS` returned no violations. The baseline verifier passed again after seeding. Removed the temporary databases and instance.

### Alpha milestones after the baseline

M0 and M1 closed at the end of Phase 1. M2 is next. The [development guide](alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) gives the planned sequence through M15.

| Milestones | Planned outcome |
|---|---|
| M2–M4 | Configure station packages and prices, onboard individual and corporate accounts, and manage fleet vehicles. |
| M5–M8 | Book fleets, enforce policies, allocate staffed capacity and verify actor permissions. |
| M9–M12 | Record service delivery, apply contract prices, issue bills and reconcile payments. |
| M13–M15 | Deliver notifications and reports, then select optional capabilities for implementation. |

### Handbook progress by phase

All 55 numbered chapters have Markdown files under [book](book/), alongside the style guide and supplementary material. Publication acceptance still requires review and reproducible examples. The [chapter tracker](docs/plans/chapter-to-code-plan.md) details Chapters 1–45. No overall release percentage is assigned because chapter presence and verified exercises measure different work.

| Phase | Available | Remaining work |
|---|---|---|
| 0 · Foundation | Repository, templates, style guide and lint configuration | Confirm rights, diagram standards and automated publication checks. |
| 1 · Foundations | Chapters 1–4 and business context | Verify terminology, glossary, diagrams and starting revision. |
| 2 · Repository intelligence | Chapters 5–11, discovery prompt, instructions and skills | Reproduce discovery and validate roles, steering and knowledge against the rebuilt solution. |
| 3 · Harness | Chapters 12–21, diagram export script and test | Demonstrate a bounded task with review, validation and metrics evidence. |
| 4 · Platform workflows | Chapters 22–28 and Claude guidance | Run comparable platform exercises and record differences. |
| 5 · Governance | Chapters 29–35 | Demonstrate security controls, approval decisions and audit records. |
| 6 · Learning | Chapters 36–45 and example steering notes | Trace a recommendation to evidence and demonstrate review, evaluation and rollback. |
| 7 · Reference system | Chapters 46–55, requirements, architecture and Alpha baseline work | Close A–C and verify each later service and operations example as it lands. |
| 8 · Release | Editorial guidance and source material | Complete appendices, reviews, publication build and release approval. |

When a checkpoint changes, record the tested revision and result, update the planning board and recalculate the counts above. Keep the historical checklists below for comparison.

## Original milestone overview

This roadmap organizes the handbook as an iterative publishing and engineering program. Dates are assigned only when maintainers approve a delivery schedule.

This is a high-level milestone overview. The original checkboxes below are historical planning states, not a current verification report. The changelog records additions through Chapter 55; no checkbox is marked complete solely by this consolidation. Use the [consolidated chapter plan and status tracker](docs/plans/chapter-to-code-plan.md) for detailed deliverables and evidence. The [December alternative draft](docs/plans/chapter-development-plan.md) remains pending review.

## Phase 0 — Repository Foundation

**Status: In progress**

- [x] Define handbook vision, audience, scope, and vendor-neutral philosophy
- [x] Freeze core terminology
- [x] Select Alpha Car Detailing as the running example
- [x] Define the book structure and chapter template
- [x] Add AI governance and self-learning harness coverage
- [x] Create repository starter structure
- [x] Create initial editorial style guide
- [ ] Approve license and publication ownership
- [ ] Configure Markdown linting, link checking, and build automation
- [ ] Approve diagram tooling and visual identity

## Phase 1 — Foundations

- [ ] Chapter 1: The Evolution of Software Development
- [ ] Chapter 2: Understanding AI Coding Agents
- [ ] Chapter 3: Comparing AI Coding Platforms
- [ ] Chapter 4: Enterprise AI Engineering
- [ ] Alpha Car Detailing business-domain overview
- [ ] Foundation diagrams and glossary entries

## Phase 2 — Repository Intelligence

- [ ] Chapter 5: Repository Discovery
- [ ] Chapter 6: Instructions
- [ ] Chapter 7: Skills
- [ ] Chapter 8: Prompts
- [ ] Chapter 9: Roles
- [ ] Chapter 10: Steering Notes
- [ ] Chapter 11: Knowledge Sources
- [ ] Initial prompt, skill, and role libraries

## Phase 3 — Harness Engineering

- [ ] Chapters 12–21
- [ ] Reference harness architecture
- [ ] Lead, developer, reviewer, validator, and evaluator role assets
- [ ] Build, test, review, and metrics evidence model
- [ ] PowerShell harness baseline

## Phase 4 — Claude Engineering and Vendor Comparisons

- [ ] Chapters 22–28
- [ ] Claude Code repository guidance
- [ ] Claude skills and commands examples
- [ ] Copilot comparison notes
- [ ] Codex comparison notes

## Phase 5 — Enterprise AI Governance

- [ ] Chapters 29–35
- [ ] Ownership model
- [ ] Security and prompt-injection guidance
- [ ] Human approval and separation-of-duties model
- [ ] Audit trail and compliance templates
- [ ] Productivity and quality metrics framework

## Phase 6 — Self-Learning AI Systems

- [ ] Chapters 36–45
- [ ] Harness memory model
- [ ] Learning evidence from builds, reviews, and pull requests
- [ ] Recommendation workflow for prompt, skill, and instruction evolution
- [ ] Knowledge graph design
- [ ] Autonomous improvement engine with mandatory approval gates

## Phase 7 — Alpha Car Detailing Reference System

- [ ] Chapters 46–55
- [ ] Business domain and bounded contexts
- [ ] Solution and deployment architecture
- [ ] .NET 10 Clean Architecture services
- [ ] Event-driven workflows
- [ ] Security, observability, CI/CD, and operational guidance
- [ ] AI-assisted feature-delivery walkthroughs

## Phase 8 — Publication and Release

- [ ] Complete appendices, glossary, decision trees, and reference libraries
- [ ] Technical review
- [ ] Security and governance review
- [ ] Copy edit
- [ ] Diagram quality review
- [ ] Generate DOCX and PDF
- [ ] Validate internal links, table of contents, and code listings
- [ ] Publish version 1.0

## Immediate Next Milestone

Reconcile current publication and companion verification status against retained evidence, then select the next milestone from the consolidated plan. The earlier Chapter 1 first-draft objective is historical; this overview does not set a new business scope or architecture.
