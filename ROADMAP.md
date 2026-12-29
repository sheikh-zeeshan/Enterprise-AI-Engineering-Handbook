# Roadmap

## Delivery snapshot

**Alpha Phase 1 has 4 of 20 tasks done (20%), 3 in progress, 13 to do and 0 blocked.** Checkpoint A remains open. The database and fixtures passed local verification. Formatting, contract approval, pipeline evidence and the harness rehearsal remain outstanding. All three Booking operations await implementation. See the [LLM handoff](PROJECT-CONTEXT.md).

[planning/task-board.json](planning/task-board.json) is the sole progress record. Import it into the [planner](planning/Alpha-Baseline-Planner.html) and save updates back to this path. Counts use only the 20 equally weighted implementation tasks (type 1). Milestones and acceptance checks overlap those tasks.

### Alpha Phase 1 delivery plan

| Stage | Done / total | In progress | To do | Evidence and remaining acceptance work |
|---|---:|---:|---:|---|
| A · Manual baseline, P1-01–11 | 4/11 | 3 | 4 | Reset, scaffold, SQL baseline and repeatable fixtures passed. Close P1-02, 04 and 07 before completing guidance, rehearsal and acceptance. |
| B · Create, P1-12–15 | 0/4 | 0 | 4 | After A, plan and implement UC-01.01. Prove successful creation, retry safety and competing requests on SQL Server. Review and accept the revision. |
| C · Appointment lifecycle, P1-16–19 | 0/4 | 0 | 4 | After B, implement UC-01.02 and UC-01.03. Test account isolation, cancellation, replacement, failed moves and retained history. Verify all three operations together and record acceptance. |
| Independent utility, P1-20 | 0/1 | 0 | 1 | Build and test the ProjectTracker console separately. The browser planner already exists. |

**Checkpoint A detail.** The [Phase 1 plan](planning/Alpha-Phase-1-Plan.md) defines the demonstrations required at each checkpoint.

| Task | Board status | What exists and what closes the task |
|---|---|---|
| P1-01 and P1-03 | Done | Legacy reset and eight-project [solution](alpha-car-detailing/AlphaCarDetailing.slnx). The API serves a health check. |
| P1-02 | In progress | ADRs 0003 and 0004 document ownership and reservations. Confirm the trusted actor, request outcomes and matching acceptance examples. |
| P1-04 | In progress | Release restore and build passed. The invalid command exited 1. Fix whitespace in SeedDatabase.cs lines 23–24 and rerun format verification. |
| P1-05 | Done | [Migration 001 and verifier](alpha-car-detailing/database/README.md) passed twice on empty LocalDB. All 26 tables verified. |
| P1-06 | Done | [SeedGenerator](alpha-car-detailing/tools/SeedGenerator/) preview left the database empty apart from migration history. Apply inserted 58 fixtures, then zero. Repeated runs preserved keys and values. |
| P1-07 | In progress | Eight tests and a manual SQL run passed. Verify the PR workflow from the repository root and include a repeatable SQL check. |
| P1-08–11 | To do | Instructions and skills exist. Validate their fit, prepare the bounded task, capture a read-only harness run and record the owner's checkpoint A decision. |

### Verification evidence

Tested the working tree at `b243293` with local solution, package and SeedGenerator changes. The generator source was untracked at verification time. Include it in the checkpoint revision for a clean-checkout rehearsal.

- **Build and tests.** From `alpha-car-detailing` with SDK 10.0.405, `dotnet build AlphaCarDetailing.slnx -c Release -m:1` restored and built eight projects with zero warnings or errors. `AlphaBaseline.cmd test` passed 3 unit, 4 architecture and 1 API component test. The test host returned HTTP 200 and Healthy for `/health`.
- **Failure checks.** `AlphaBaseline.cmd invalid-mode` exited 1 as expected. `dotnet format AlphaCarDetailing.slnx --verify-no-changes --no-restore` exited 1 with three WHITESPACE diagnostics. The companion workflow under `alpha-car-detailing/.github/workflows/` has no SQL step. No root PR workflow was found.
- **Database.** On disposable SQL Server LocalDB 17.0.4025.3, applied [001](alpha-car-detailing/database/migrations/001-retail-booking.sql) twice. [Baseline verification](alpha-car-detailing/database/verify/001-baseline.sql) returned revision 1 and 26 tables on both runs with the same application timestamp. Verified 26 primary keys, 38 foreign keys, 25 checks, three active-slot indexes and empty Booking tables.
- **Fixtures.** Ran a temporary copy of the Release console against an isolated `src/App_Data/alphadb.mdf` with `preview` and `apply --date 2030-01-15 --seed 101 --count 2` using the same options for each run. Two account–vehicle links, a PKR 800 price and 20 staffed slots across five bays and five technicians covered 08:00–09:00 UTC. A further replay added zero rows. Full table snapshots matched and `DBCC CHECKCONSTRAINTS` returned no violations. The baseline verifier passed again after seeding. Removed the temporary databases and instance.

### Alpha milestones after the baseline

The [development guide](alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) sets the build order. M0 is underway. M1 has schema preparation and awaits the first business endpoint. M2–M15 are planned with no corresponding delivered application workflows identified in this checkout. Reference tables and seed data support early Booking tests.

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
