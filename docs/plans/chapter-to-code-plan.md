# Enterprise AI Engineering Handbook

## Chapter-to-code implementation plan for Chapters 1–45

> Consolidated on 12 December 2026 from the root implementation plan, development tracker, and Chapters 1–10 artifact checklist. Repository paths in prose are relative to C:\AIHandbook unless a command or link states otherwise. Original milestone scopes, requirements, acceptance criteria and historical verification claims are retained; consolidation does not approve a stack change or reset.

The [December alternative draft](chapter-development-plan.md) remains separate and pending review. Its proposed runtime, project layout and rebuild strategy do not supersede this material merely because that draft is newer. The [application start guide](../../alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) describes the business-use-case sequence; the two milestone tracks must remain explicitly distinguished.

- [Chapter status and completion tracker](#chapter-status-and-completion-tracker)
- [Chapters 1–10 detailed artifact checklist](#chapters-1-10-detailed-artifact-checklist)


Continue in the existing handbook repository at `C:\AIHandbook`. Use `alpha-car-detailing/` as the running .NET 10 application, `harness/` for the shared workflow, and `examples/` for the reader-facing labs. The existing code guide identifies Chapters 1–7 as the baseline. Verify those seven mappings before moving into Chapter 8, **Prompts**, as the first implementation story.

The proposed checkpoints and outputs below are release targets. A chapter can teach through application code, a reusable engineering artifact, a test, or analysis of a recorded run. Each chapter still needs a reader action and an observable result. Keep Chapter 20.2, **Scratchpad and Run Workspace**, as a companion to Chapter 20. The implementation scope here ends with the Chapter 45 capstone.

## Start with the existing Booking Service

From `alpha-car-detailing/`, use the SDK policy in `global.json`. The solution already contains a Booking domain, direct application services, EF Core with SQLite, a minimal API, and domain and integration tests. Preserve those choices while building the core Harness. Introduce new application behavior when a lab needs it, and use versioned fixtures for later services and event contracts that the baseline does not yet implement.

```powershell
dotnet --version
dotnet restore AlphaCarDetailing.sln
dotnet build AlphaCarDetailing.sln --no-restore
dotnet test AlphaCarDetailing.sln --no-build
dotnet run --project src/Services/Booking/AlphaCarDetailing.Booking.Api
```

Use the local address printed by the API. Check `/health/live` and `/health/ready` for a `200` response. The sample maps generic health checks to both routes. Create a synthetic booking with `POST /api/bookings` and expect `201`. Use its returned ID with `GET /api/bookings/{bookingId}` and expect `200` with the matching ID. Generate a future UTC appointment because the date hard-coded in `README-code.md` has passed. Use a disposable local database for repeatable runs. Record the SDK, Git revision, exit codes, and what passed.

Run the existing companion checks from the same directory with PowerShell.

```powershell
./scripts/discovery/list-projects.ps1
./scripts/instructions/validate-instructions.ps1
./scripts/skills/validate-skills.ps1
```

During planning, a clean copy reported seven projects and passed validation for four Instruction documents and eight Skills. The SDK selected in that copy was `10.0.401` under the repository’s SDK policy. Package restore stopped at `NU1301` because the current environment could not resolve `api.nuget.org`. Build, tests, and the HTTP smoke test remain open in M0. Repeat them in an environment with access to the configured package source before marking the Chapter 7 checkpoint verified.

## Repository and checkpoint design

| Location | Use |
| --- | --- |
| `book/` | Add a short **Code companion** block to each chapter’s hands-on section. Link to its lab at a verified checkpoint. |
| `alpha-car-detailing/` | Maintain the sample application, tests, ADRs, and application-specific agent guidance. Extend the Booking Service through its existing entry points. |
| `examples/chXX-<slug>/` | Proposed location for a lab README, small synthetic inputs, and a verifier or expected-result file. Reference shared code and fixtures in place. |
| `harness/` | Put the local runner, shared run artifacts, policy checks, learning components, and their tests here. Keep the first runner compatible with the roadmap’s PowerShell baseline. Use C# for shared logic that benefits from typed contracts and tests. |
| `prompts/`, `skills/`, `harness/roles/` | Own shared Prompt, Skill, and Role assets. Document whether a sample-specific artifact lives under `alpha-car-detailing/` and which file owns the rule if a platform uses a thin entry point. |
| `.github/workflows/` | Run handbook-level checks from the repository root. Use `alpha-car-detailing/` as the working directory for app checks. Review the existing app-local workflow as the starting point. |

Use one cumulative codebase. For each published lab, record a **start revision** and a **verified revision**. Give readers named Git tags at meaningful checkpoints, with exact commits for individual chapters as needed. Suggested tags are `companion/ch07`, `companion/ch11`, `companion/ch21`, `companion/ch28`, `companion/ch35`, and `companion/ch45`. Use an existing historical commit only after checking its lab. If the early code arrived in a single baseline, let Chapters 1–7 share that checkpoint and document a different inspection or exercise for each.

Initially one local runner can read task fixtures, replay example agent outputs, invoke known build/test checks, and save a manifest. Add a documented Claude Code workflow as the primary live path. Give GitHub Copilot and OpenAI Codex the same task, artifacts, and acceptance criteria where their workflow materially differs. Keep the required reader path executable with the local SDK and checked-in inputs. Clearly label any live lab with its account, tool, and permission prerequisites. Initial package restore may require dependency access.

## Chapter-by-chapter alignment

Treat each row as a proposed implementation issue. Read the chapter’s learning objectives and hands-on example before coding, then confirm names, paths, and outcomes against that example. **Existing baseline** denotes an artifact reported in the code guide and due for verification. The remaining rows are planned work.

### Chapters 1–7 — Verify the existing baseline

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 1 · The Evolution of Software Development | Existing solution bootstrap, business overview, architecture vision, and health endpoint. | Run Booking and identify which work the build and health checks automate. |
| 2 · Understanding AI Coding Agents | Existing build/test scripts, agent workflow, and completion-evidence template. | Run the checks and fill in a completion record with command results and the human review step. |
| 3 · Comparing AI Coding Platforms | Existing `CLAUDE.md`, `AGENTS.md`, Copilot guidance, and shared Instructions. | Give each workflow the same task fixture and compare its plan or saved transcript against the same acceptance criteria. |
| 4 · Enterprise AI Engineering | Existing Clean Architecture projects, Booking bounded context, and ADRs. | Trace one dependency from API to Application, then explain the ADR decision that defines the baseline. |
| 5 · Repository Discovery | Existing repository map, build guide, risk register, and discovery scripts. | Regenerate or verify the inventory against the solution and locate the test entry point. |
| 6 · Instructions | Existing root guidance, `instructions/` library, and validation script. | Resolve the Instructions for a Booking change and verify an applicable convention. |
| 7 · Skills | Existing Skill template, governed library, and Booking vertical slice. | Follow the domain-behavior Skill and verify Booking create/retrieve with the domain and integration tests. |

### Chapters 8–11 — Give the agents a governed task context

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 8 · Prompts | Add the `ACD-BOOK-042` corporate fleet-booking task Prompt and linked implementation, review, and validation Prompts. Map its acceptance criteria to evidence. | Trace one account, station, booking window, package, and purchase order, with 1–50 registered vehicles, from task input to expected checks. Catch a missing input or evidence link. |
| 9 · Roles | Define Role responsibilities, authority, input/output, and handoff records for a staged booking workflow. | Pass a Lead plan to the Developer and flag an attempt by a Role to take a decision outside its authority. |
| 10 · Steering Notes | Reuse the quarterly fleet-booking Steering Note under `harness/search/` and annotate its mission, release priorities, scope, and lifetime. | Resolve which work belongs in the current increment and identify a conflict that requires escalation. |
| 11 · Knowledge Sources | Create the `ACD-FLEET-284` source manifest for recurring fleet bookings. Record authority, owner, freshness, applicability, and citations. | Cite the approved source for a business rule and flag stale or conflicting evidence. |

### Chapters 12–21 — Execute and measure the Harness

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 12 · What Is a Harness? | Run a minimal PowerShell Harness against a fleet registration and recurring scheduling fixture. Save the plan, checks, decision checkpoint, and PR summary. | A passing run produces an evidence bundle. A failed check stops or follows the documented bounded retry. |
| 13 · Harness Architecture | Formalize the stages and artifact contracts for `ACD-FLEET-BOOKING-001`, including independent validation and evaluation. | Trace the same run ID across stages and show that a Developer result cannot stand in for a required gate result. |
| 14 · Lead Agent | Produce a discovery-backed plan naming scope, relevant Skills, affected files, risk, verification, and handoffs. | The plan cites source evidence and can be rejected or escalated when required context is unresolved. |
| 15 · Developer Agent | Deliver the chapter’s `POST /api/fleet-bookings` increment. Cover authorization, vehicle and station rules, persistence, and applicable `FleetBookingCreated` evidence. | The focused diff and tests show accepted and denied requests. A final implementation record lists exactly what ran. |
| 16 · Reviewer Agent | Review the pinned `ACD-FLEET-142` corporate-booking diff using the chapter’s API and event contract. | Submit a finding with location, severity, evidence, and disposition. Trace a verified fix to its follow-up diff. |
| 17 · Validator Agent | Run the applicable build, contract, transactional consistency, OpenAPI, and configuration checks on the reviewed revision. | A failed check, missing required result, or revision mismatch blocks the delivery step. |
| 18 · Evaluator Agent | Apply the business rubric for multi-vehicle bookings to the validated result. Include fleet membership, active status, authorization, maximum size, event outcome, and single-vehicle compatibility. | Compare the business evaluation with the Validator Agent report and explain each unmet criterion using evidence. |
| 19 · Population | Split `GOAL-1042`, inspection before `ReadyForDetailing`, into dependent work items with atomic claim and bounded retries. | Run two claim attempts and observe a single claim. Trace a blocked dependent item and an exhausted retry. |
| 20 · Metrics | Aggregate Population, run, and gate events into a report covering success, latency, rework, reliability, and cost. | Recalculate a published rate or percentile from the seed records and identify its denominator. |
| 20.2 · Scratchpad and Run Workspace | Pause and resume a detailing-location or compatible `FleetBookingCreated` example using saved plan, handoffs, and evidence. | Resume from a verified checkpoint. Detect a changed revision or input that invalidates saved state. |
| 21 · Enterprise Harness Patterns | Use shared orchestration with Booking, Fleet, and Billing repository profiles, including worker isolation and repository-specific checks. | Replay two profiles and see which checks and permissions each profile selects. |

Chapters 15–17 use different endpoint and event names. Maintain an explicit fixture or contract mapping for each example. Choose one canonical runnable booking increment and update its book references if the interface is intentionally standardized. For a chapter that teaches architecture beyond the baseline, list the executable fixture or prerequisite that supplies it.

### Chapters 22–28 — Apply the workflow with Claude Code

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 22 · CLAUDE.md | Exercise root and Booking-specific Claude guidance against shared Instructions and gate mappings. | Identify the applicable guidance and flag a scope conflict. Verify tool behavior in the live walkthrough. |
| 23 · Claude Skills | Exercise `add-application-command` with the fleet cancellation scenario using a scoped fixture or its documented application prerequisite. | Verify authorization, the recorded cancellation reason, a single cancellation event, and the listed tests. |
| 24 · Claude Commands | Provide thin commands for discovery, planning, implementation, review, validation, evaluation, test, repair, and goals. Reuse the cancellation case. | Trace a command call to the shared procedure and observe its expected artifact and exit status. |
| 25 · Claude Memory | Replay stale synchronous HTTP advice against current repository evidence for event and outbox behavior. | Identify the contradiction, cite the current source, and save a correction proposal. |
| 26 · Tool Calling | Add a repository-scoped adapter for named build and test operations. Use the duplicate-booking retry scenario and record tool outcomes. | Observe permitted checks, rejection of work outside the configured scope, and correlated audit records. |
| 27 · Planning Mode | Produce a fleet-booking plan with scope, risks, assumptions, tasks, and validation criteria in a read-only session. | Compare the plan with the rubric and confirm that source files are unchanged. |
| 28 · Enterprise Workflows | Run `ACD-FLEET-028`, the monthly booking allowance, through planning, change, review, gates, evaluation, and a reviewable PR artifact. | Resume from saved state. Trace authorization, idempotency, concurrency, event publication, and regression checks to the accepted result. |

### Chapters 29–35 — Govern and assess delivery

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 29 · AI Governance | Model delegation for corporate bookings, including organization scope, expiry, revocation, and accountable owners. | Resolve the authorizing Role and show the outcome for authorized and revoked fixtures. |
| 30 · Security | Run the failed or incomplete fleet-bookings report scenario with synthetic data and scoped access. Cover protected files and sensitive-data handling through defensive checks. | An unauthorized request is denied, required checks run independently, and evidence records the outcome without sensitive contents. |
| 31 · Human Approval | Pause a recurring fleet release at approval for its shared event, corporate data, or migration impact. Bind the decision to the revision and scope. | The prescribed human decision can proceed through the release gate. Missing, expired, revoked, or revision-mismatched approvals block it. |
| 32 · Audit Trails | Record `ACD-284` booking limits across API and import paths with task, run, authorization, outcome, diff, check, and decision evidence. | Reconstruct a single timeline and check that duplicate ingestion preserves the original event identity. |
| 33 · Policies | Evaluate the fleet analytics provider rule before a tool operation. Give the lab one restricted input and one approved, data-minimized input. | The policy decision explains the denial or approval and records the rule version. |
| 34 · Compliance | Map the multi-location, account-scoped fleet-booking requirements to controls, gates, evidence, owners, and approval. | A manifest identifies which evidence supports each control and which missing item prevents release. |
| 35 · Productivity Metrics | Compare accepted delivery for the configurable active-booking limit using common scope, quality criteria, and Harness events. | Compute time to accepted result, human rework, and cost per accepted outcome with traceable denominators. |

### Chapters 36–45 — Learn from the Harness

| Chapter | Companion work | What the reader verifies |
| --- | --- | --- |
| 36 · Static vs Adaptive Harnesses | Replay the same corporate fleet booking-limit records through a static runner and an adaptive recommendation path. | Both preserve the existing checks. The adaptive run records a proposal and the evidence behind it. |
| 37 · Harness Memory | Store a validated remediation for duplicate bookings during retries, with provenance, scope, and an approval record. | Retrieve the approved, relevant entry and exclude stale, unapproved, or out-of-scope entries. |
| 38 · Learning from Builds | Normalize build and retry records for the recurring fleet booking example. Group compilation and dependency failures by verified signature. | Distinguish repeated engineering failures from an infrastructure retry and trace a candidate remediation to its build evidence. |
| 39 · Learning from Reviews | Normalize confirmed Booking review findings with evidence and dispositions, including a Clean Architecture dependency finding. | Count verified recurrence across independent changes and link a recommendation to resolved findings. |
| 40 · Learning from Pull Requests | Replay a versioned set of fleet endpoint PRs with diffs, review cycles, gate results, and dispositions. | Reconstruct a PR’s timeline and report recurrence with an explicit eligible-change denominator. |
| 41 · Skill Evolution | Draft a versioned change to the Transactional Outbox Skill for `FleetBookingCreated`. Replay prior misses and passing controls. | See the candidate’s validation results and the decision required to adopt it. |
| 42 · Prompt Evolution | Compare the existing feature-development Prompt with a candidate under the same tasks and rubric. | Attribute changes in task fidelity and evidence completeness to the candidate comparison, with held-out results visible. |
| 43 · Instruction Evolution | Propose a scoped Instruction refinement for direct database access across service boundaries. Check authority and precedence. | Detect a conflicting or out-of-scope change and produce a proposal for the responsible owner. |
| 44 · Knowledge Graph | Trace `BookingConfirmed` through versioned consumers, owners, and checks. Verify graph edges against subscription and contract artifacts. | Identify the affected consumers for the optional `FleetAccountReference` field and report a stale or unverified relationship with its source. |
| 45 · Autonomous Improvement Engine | Implement the `AIE-045` capstone for an event-change Skill revision, with replay, exact-revision approval, activation, and recovery. | Reproduce the two omissions over three comparable changes and trace a restored revision back to the original evidence. |

## Author build order and release gates

| Milestone | Work in order | Ready when |
| --- | --- | --- |
| M0 · Baseline, Chapters 1–7 | Verify the current solution, document setup from a clean clone, reconcile the seven existing code mappings, and record the first working revision. | A fresh checkout builds, tests, and completes the Booking smoke test with the documented commands. |
| M1 · Context, Chapters 8–11 | Add the first governed Prompt, then Role assets, a Steering Note, and approved knowledge sources. Give a single fleet booking task versioned inputs for all four labs. | A reader can assemble the task context and trace the source and version of each input. |
| M2 · Harness, Chapters 12–21 | Build the local PowerShell workflow and run manifest, then implement the Role handoffs, checks, outcome rubric, and metrics. Start with captured outputs before adding live provider workflows. | One scenario completes end to end. A failing gate produces actionable evidence and blocks progression. |
| M3 · Platform workflows, Chapters 22–28 | Apply the shared workflow in Claude Code, exercise equivalent paths where Copilot or Codex differ, and record a full fleet booking delivery run. | A reader can reproduce the shared acceptance checks using the replay or run the documented live workflow with the listed prerequisites. |
| M4 · Governance, Chapters 29–35 | Teach the ownership model, restrictions, human approval, audit, Policy, compliance evidence, and measurement. Exercise these controls on the same delivery run. | A missing permission, failed gate, or stale approval blocks the applicable action. An audit record explains the decision. |
| M5 · Learning, Chapters 36–45 | Add memory and evidence ingestion, then artifact evolution and Knowledge Graph queries. Finish with the AIE-045 replay and recovery exercise. | A clean run reproduces the capstone and links the final effective revision to the evidence, validation, decision, release, and rollback. |

Implement governance controls when the runner first needs them, then expose their configuration and failure modes in Chapters 29–35. In particular, a local replay can generate a reviewable PR artifact at Chapter 28. A live merge or activation needs enforceable checks and authorization from the first time that operation exists.

At Chapter 12, start a versioned run manifest with the task and run IDs, input and repository revisions, stage and result, and references to generated artifacts. Add check applicability and outcome at Chapter 17, then owner and decision details when governance is exercised. The later learning chapters should read those same records. Store synthetic source records with the lab and keep generated output in a disposable run directory. This gives the reader evidence to inspect at each stage and gives Chapter 45 a consistent history to replay.

### First five working sessions

1. **Verify Chapters 1–7.** Run the baseline in a clean checkout, fix any setup issue in its own change, and record the verified commit and SDK. Check that the documentation matches the actual scripts and routes.
2. **Define Chapter 8’s task and expected outputs.** Use `ACD-BOOK-042` from the manuscript. Make a small fixture, choose one authoritative location for the Prompt, and link to the existing Instructions and Skill.
3. **Implement and verify the Chapter 8 lab.** Add the Prompt, a sample response or expected output, and a simple verifier. Check a complete output and a deliberately incomplete one. Record any live Claude Code steps as a separate recipe within the lab.
4. **Try the lab as a reader.** Start at the baseline revision, run the lab using only its README, and check the expected result. Add the exact command, example output, and exercise to the manuscript at the right checkpoint.
5. **Carry the artifact into Chapters 9–11.** Feed the Chapter 8 task into a Role handoff. Add the Steering Note and approved knowledge evidence on the same scenario so Chapter 12 has a working input bundle for orchestration.

Split bigger chapters into a core lab and an extension. Open one implementation issue per chapter and group small dependent chapters into one release only after each has its own verifier and manuscript link.

### First implementation issue — Chapter 8 Prompts

Start from the verified Chapter 7 revision. Place the shared Prompt under the existing `prompts/tasks/` library, for example `prompts/tasks/booking/ACD-BOOK-042-add-corporate-fleet-booking.md`. The manuscript example uses `prompts/booking/`. Resolve the path in the first implementation issue and point the book and lab to the same file.

| Deliverable | Acceptance check |
| --- | --- |
| Task Prompt and versioned input fixture | The task states the booking scope, required inputs, allowed changes, relevant Chapter 6 Instructions and Chapter 7 Skills, expected outputs, and escalation conditions. |
| Implementation, review, and validation Prompts | Each uses the same task and acceptance criteria. Each produces the handoff or evidence its recipient needs. |
| Acceptance-evidence matrix and verifier | A complete captured run can be checked locally. A fixture missing a required detail, such as the corporate account reference or a boundary check for 51 vehicles, gets a specific diagnostic. |
| Reader lab | The README names the start revision, exact local command, expected pass and failure outputs, and where to find the captured artifacts. The exercise changes one task constraint and asks the reader to update the affected checks. |

The Chapter 8 lab can replay the approved task context and sample responses while later chapters implement the fleet behavior. Mark account permissions, pricing rules, event publication, and other features outside the current Booking baseline as fixture inputs or future implementation prerequisites.

## Reader workflow for every chapter

1. **Start** at the commit or tag printed in the chapter. Check the lab’s SDK, shell, and any prerequisites. Readers who skip chapters can use the prepared start state.
2. **Inspect** the files named in the lab and follow the connection from the learning objective to the code, configuration, evidence, or decision record.
3. **Run** the exact command in the listed working directory. The lab explains any setup, generated file locations, and repeat-run cleanup.
4. **Verify** the result using the listed test, output field, golden file, exit status, or rubric. Compare the result with the example in the book.
5. **Extend** the exercise by changing one input or assumption. Use a focused check or answer rubric to assess the result, then carry the output into the next chapter if listed as a dependency.

Use this block in the lab README and link to it from the chapter. Keep commands and expected results in the lab as the maintained copy.

```markdown
## Code companion

- Learning objective
- Start checkpoint and verified checkpoint
- Prerequisites and working directory
- Files to inspect or change
- Exact setup and run commands
- Expected result and verification command or rubric
- Exercise, expected output, and reset instructions
- Artifact used by the next chapter, where applicable
```

An author can mark a lab ready when its chapter reference resolves, its setup works from the published start state, its expected behavior and relevant failure case are verifiable, and a second run or reset gives a predictable result. Run the deterministic labs in CI on the platforms the book claims to support. Keep live platform walkthroughs in an explicit review pass and record which tool version or environment was used.

## Chapter 45 capstone acceptance

Use the manuscript’s `AIE-045` evidence bundle as the integration target for preceding chapters. Give the author and reader the following checkpoints in the capstone lab.

1. **Normalize and count evidence.** Preserve source references and link PR 458’s interrupted attempt to its retry. PRs 451 and 458 account for two confirmed downstream omissions across three comparable changes, including the clean PR 446. Preserve the interrupted attempt’s unknown validation outcome.
2. **Verify dependencies and choose the owning artifact.** Confirm the Notification and Fleet Service consumers against subscription declarations and contract fixtures. Use the evidence to propose a scoped change to the event-change Skill. Record alternatives and confidence separately from impact.
3. **Replay the exact candidate.** Pair baseline and candidate on the two historical omissions, a clean event change, an unrelated change, an incompatible payload, and a missing graph edge. Require coverage on applicable cases, no redundant checks on the controls, a block on incompatibility, and a verified check or escalation for the missing edge. Include the version-pinned unaffected consumer as an exercise or additional regression case. Report timing separately with a recorded budget and case count.
4. **Exercise the decision boundary.** Bind evidence, validation, and the recorded human decision to the proposal, candidate revision, and base revision. Simulate denied activation with missing or stale approval and with a failed gate. Activate the candidate in local lab state using a clearly labeled fixture decision.
5. **Exercise rollback.** Replay the manuscript’s two false blocks within the first ten eligible changes. Restore the previous approved compatible version, confirm the effective revision on a fresh run, and show that required gates still execute. Reconstruct the audit trail from the final run back through rollback, activation, decision, replay, and original PR evidence.

Label the capstone’s PRs, decisions, and timings as synthetic or recorded lab inputs where applicable. Exercises can share the same evidence package so readers can verify correlation, dependency claims, candidate choice, conflicting signals, recovery criteria, and traceability independently.

## Manuscript and repository references

Use the chapter files in `book/` and their `planning/chapter-XX-outline.md` counterparts for lab scope. The existing implementation references are `alpha-car-detailing/README-code.md`, `alpha-car-detailing/README-codeartifacts.md`, and `alpha-car-detailing/global.json`. The root `README.md`, `ROADMAP.md`, `harness/README.md`, and `CONTRIBUTING.md` define the existing repository layout and editorial direction. For the capstone, use `book/45-autonomous-improvement-engine.md` and its Hands-on Example and Exercises sections.

## Chapter status and completion tracker

The following statuses are inherited planning records, not newly executed verification. Record an exact revision and retained evidence when a row is completed.

## M0 · Verify the Booking baseline · Chapters 1–7

**Milestone gate** — A clean checkout restores, builds, passes tests, and completes a Booking create/read smoke test. Suggested checkpoint `companion/ch07`.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 1 · The Evolution of Software Development | Verify the solution bootstrap and document the first local Booking run. | `alpha-car-detailing/AlphaCarDetailing.sln`, `alpha-car-detailing/docs/business/business-overview.md`, proposed run record in `examples/ch01-baseline/`. | The API starts from the documented commands and `/health/live` returns `200`. | Verify baseline | Unverified | Not recorded in this tracker |
| 2 · Understanding AI Coding Agents | Run the project build and test workflow and capture the work needed for human review. | `alpha-car-detailing/scripts/build.ps1`, `alpha-car-detailing/scripts/test.ps1`, proposed `examples/ch02-agent-workflow/completion-record.md`. | A reader reproduces the checks and records the command outcomes and review step. | Verify baseline | Unverified | Not recorded in this tracker |
| 3 · Comparing AI Coding Platforms | Walk through the same sample task with the existing platform entry points or saved output. | `alpha-car-detailing/CLAUDE.md`, `alpha-car-detailing/AGENTS.md`, `alpha-car-detailing/.github/copilot-instructions.md`, proposed `examples/ch03-platform-comparison/comparison.md`. | The comparison uses the same task and acceptance criteria and identifies which repository guidance each workflow used. | Verify baseline | Unverified | Not recorded in this tracker |
| 4 · Enterprise AI Engineering | Verify the Booking project references and the architecture described in the ADRs. | `alpha-car-detailing/docs/adr/0001-use-clean-architecture.md`, `alpha-car-detailing/docs/adr/0002-defer-cqrs.md`, projects in `alpha-car-detailing/src/Services/Booking/`. | A reader traces API → Application → Domain and identifies where Infrastructure implements an Application port. | Verify baseline | Unverified | Not recorded in this tracker |
| 5 · Repository Discovery | Check the project inventory, dependency map, build entry point, and known risks. | `alpha-car-detailing/scripts/discovery/list-projects.ps1`, `alpha-car-detailing/docs/repository-discovery/`. | The inventory agrees with the solution and points to the Booking source and test entry points. | Verify baseline | Unverified | Not recorded in this tracker |
| 6 · Instructions | Verify that current Instructions can be found, validated, and applied to a Booking change. | `alpha-car-detailing/AGENTS.md`, `alpha-car-detailing/instructions/`, `alpha-car-detailing/scripts/instructions/validate-instructions.ps1`. | The validator passes and the lab identifies which applicable Instructions govern the change. | Verify baseline | Unverified | Not recorded in this tracker |
| 7 · Skills | Validate the Skill library and verify Booking create/retrieve from the baseline. | `alpha-car-detailing/skills/add-domain-behavior/SKILL.md`, `alpha-car-detailing/scripts/skills/validate-skills.ps1`, `alpha-car-detailing/tests/Services/Booking/`. | The Skills validate. Domain and API tests pass. Creating a booking returns `201` and reading the returned ID returns `200`. | Verify baseline | Unverified | Not recorded in this tracker |

Prior verification found seven projects and passed the Instruction and Skill validators in a clean copy. NuGet package restore was blocked by DNS in that environment. Keep the build, tests, and API smoke test open until a full run succeeds.

## M1 · Deliver governed task context · Chapters 8–11

**Milestone gate** — A reader can assemble the fleet-booking task from versioned Prompts, Roles, a Steering Note, and approved source evidence. Suggested checkpoint `companion/ch11`.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 8 · Prompts | Implement the `ACD-BOOK-042` task and its implementation, review, and validation Prompts. Map each acceptance criterion to evidence. | `prompts/tasks/booking/ACD-BOOK-042-add-corporate-fleet-booking.md`, `examples/ch08-prompts/` with fixture, evidence matrix, and verifier. | The complete case passes. A case missing a required account detail or vehicle-limit check produces a specific diagnostic. | Planned | Unverified | Not recorded in this tracker |
| 9 · Roles | Define the authority, input, output, and handoff for each Role in the fleet-booking scenario. | `harness/roles/`, `examples/ch09-roles/handoff.json`. | A valid Lead-to-Developer handoff passes. An out-of-authority decision is flagged. | Planned | Unverified | Not recorded in this tracker |
| 10 · Steering Notes | Exercise the quarterly fleet-booking Steering Note and its limits. | Existing `harness/search/steering-note.md`, `examples/ch10-steering-notes/scope-cases.json`. | The lab identifies an in-scope request and sends a conflicting or out-of-scope request for review. | Planned | Unverified | Not recorded in this tracker |
| 11 · Knowledge Sources | Assemble approved sources for the `ACD-FLEET-284` recurring fleet-booking scenario. | `harness/knowledge/`, `examples/ch11-knowledge-sources/source-manifest.json`. | A reader cites the owner and revision for a rule and flags a stale or conflicting source. | Planned | Unverified | Not recorded in this tracker |

## M2 · Run and measure the Harness · Chapters 12–21

**Milestone gate** — One local Harness run produces traceable handoffs, independent validation, business evaluation, and metrics. A failed gate stops the applicable step. Suggested checkpoint `companion/ch21`.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 12 · What Is a Harness? | Build the first local runner for a fleet registration and recurring scheduling fixture. | `harness/scripts/run-harness.ps1`, `examples/ch12-harness/` with task, run manifest, and PR summary. | The passing fixture produces an evidence bundle. The failing fixture stops or follows the bounded retry rule. | Planned | Unverified | Not recorded in this tracker |
| 13 · Harness Architecture | Define the stage contracts and separate implementation results from gate decisions for `ACD-FLEET-BOOKING-001`. | `harness/contracts/run-manifest.schema.json`, `examples/ch13-harness-architecture/stage-handoffs.json`. | Each handoff carries the same run ID, and a Developer result cannot satisfy the validation gate. | Planned | Unverified | Not recorded in this tracker |
| 14 · Lead Agent | Build a discovery-backed plan and send a versioned handoff to the Developer. | `harness/roles/lead-agent.md`, `examples/ch14-lead-agent/implementation-plan.md`. | The plan cites sources and defines scope, Skills, risks, and checks. Missing context triggers escalation. | Planned | Unverified | Not recorded in this tracker |
| 15 · Developer Agent | Implement `POST /api/fleet-bookings` as a vertical slice and capture the applicable `FleetBookingCreated` evidence. | Booking feature files under `alpha-car-detailing/src/Services/Booking/`, `examples/ch15-developer-agent/implementation-record.json`, versioned fixtures for unavailable services. | Tests cover approved and denied requests. The record ties the API and event behavior claimed by the chapter to the tested revision. | Planned | Unverified | Not recorded in this tracker |
| 16 · Reviewer Agent | Run an independent review of `ACD-FLEET-142` and track a confirmed finding through remediation. | `harness/roles/reviewer-agent.md`, `examples/ch16-reviewer-agent/review-findings.json`. | Each actionable finding identifies its location, severity, evidence, and disposition. A fixed finding links to the follow-up diff. | Planned | Unverified | Not recorded in this tracker |
| 17 · Validator Agent | Run applicable build, API, event, persistence, and configuration checks for the reviewed revision. | `harness/roles/validator-agent.md`, `examples/ch17-validator-agent/gate-report.json`, relevant service tests. | A failed check, missing required result, or revision mismatch blocks progression. | Planned | Unverified | Not recorded in this tracker |
| 18 · Evaluator Agent | Score the multi-vehicle fleet-booking outcome against the chapter’s business rubric. | `harness/roles/evaluator-agent.md`, `examples/ch18-evaluator-agent/evaluation-rubric.md`, `evaluation-report.json` in the lab. | The report traces eligibility, authorization, size limit, event outcome, and single-vehicle compatibility to evidence. | Planned | Unverified | Not recorded in this tracker |
| 19 · Population | Model dependent work items and claims for inspection before `ReadyForDetailing` in `GOAL-1042`. | `harness/population/`, `examples/ch19-population/goal-1042.json`, claim and retry test output. | Two workers competing for the same item produce one claim. Dependency blocking and retry exhaustion are visible. | Planned | Unverified | Not recorded in this tracker |
| 20 · Metrics | Aggregate run, gate, and Population events into quality, reliability, latency, rework, and cost measures. | `harness/metrics/`, `examples/ch20-metrics/seed-events.jsonl` and `metrics-report.json`. | A reader can recompute a rate or percentile from the source events and identify the eligible denominator. | Planned | Unverified | Not recorded in this tracker |
| 20.2 · Scratchpad and Run Workspace | Persist plan, handoffs, and evidence so a detailing-location or event-change run can stop and resume. | `examples/ch20-2-run-workspace/` with scratchpad, saved run manifest, and resume case. | A run resumes from its verified checkpoint. Changed input or revision invalidates stale saved state. | Planned | Unverified | Not recorded in this tracker |
| 21 · Enterprise Harness Patterns | Run the shared workflow with different Booking, Fleet, and Billing profiles. | `harness/profiles/`, `examples/ch21-harness-patterns/profile-comparison.json`. | Two selected profiles choose the expected checks and permissions, with isolated outputs. | Planned | Unverified | Not recorded in this tracker |

Keep Chapters 15–17’s route and event variants explicit. Use pinned fixtures for dependencies the current app has yet to implement. See the architecture guide for when to add Confirm Booking, the outbox, Notifications, and Fleet as real runtime components.

## M3 · Exercise platform workflows · Chapters 22–28

**Milestone gate** — A reader can replay a complete governed delivery workflow and follow the primary Claude Code path when the live prerequisites are available. Suggested checkpoint `companion/ch28`.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 22 · CLAUDE.md | Verify shared and Booking-scoped guidance against a task that exercises both scopes. | Existing `alpha-car-detailing/CLAUDE.md`, `examples/ch22-claude-md/guidance-check.md`. | The relevant guidance and gate mappings are identified and a conflicting scope is explained. | Planned | Unverified | Not recorded in this tracker |
| 23 · Claude Skills | Exercise `add-application-command` on the fleet cancellation scenario with the required domain and persistence fixture. | Proposed `alpha-car-detailing/skills/add-application-command/SKILL.md`, `examples/ch23-claude-skills/cancellation-fixture.json`. | The case verifies authorized cancellation, a recorded reason, one event, and regression tests. | Planned | Unverified | Not recorded in this tracker |
| 24 · Claude Commands | Provide command entry points that reuse the shared discovery, planning, implementation, and validation procedures. | `examples/ch24-claude-commands/` with command definitions, procedure links, and outputs. | A reader can trace a command to its shared procedure and verify the expected artifact or exit status. | Planned | Unverified | Not recorded in this tracker |
| 25 · Claude Memory | Compare stale synchronous HTTP advice with current event and outbox evidence. | `examples/ch25-claude-memory/memory-records.json`, `correction-proposal.md` in the lab. | The stale entry is flagged with a source citation and a reviewable correction proposal. | Planned | Unverified | Not recorded in this tracker |
| 26 · Tool Calling | Exercise approved repository-local build and test operations and the denial of work outside configured scope. | `harness/scripts/` tool adapter, `examples/ch26-tool-calling/tool-policy.json` and `tool-audit.jsonl`. | Allowed calls record an outcome. Denied calls produce an audit decision without executing. | Planned | Unverified | Not recorded in this tracker |
| 27 · Planning Mode | Produce the fleet-booking plan in a read-only session with scope, assumptions, risks, and validation criteria. | `examples/ch27-planning-mode/plan.md`, `plan-rubric.md`, and source-diff evidence. | The plan passes the rubric and the source diff is empty. | Planned | Unverified | Not recorded in this tracker |
| 28 · Enterprise Workflows | Deliver the `ACD-FLEET-028` monthly-allowance workflow through review and a PR handoff. | `examples/ch28-enterprise-workflows/` with task manifest, PR summary, gate report, and resume case. | A reader can resume a saved run and trace allowance, authorization, concurrency, idempotency, and event checks to the result. | Planned | Unverified | Not recorded in this tracker |

## M4 · Enforce governance and measure delivery · Chapters 29–35

**Milestone gate** — A governed action blocks when authority, approval, or mandatory evidence is missing. The audit trail explains why. Suggested checkpoint `companion/ch35`. Enforce any control required for a live operation as soon as that operation is introduced.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 29 · AI Governance | Model delegation, scope, expiry, and revocation for corporate booking authority. | `examples/ch29-ai-governance/authority-matrix.md` and `delegation-cases.json`. | The lab identifies the responsible Role and distinguishes an active delegation from a revoked or expired one. | Planned | Unverified | Not recorded in this tracker |
| 30 · Security | Verify project and data access boundaries when producing the synthetic incomplete-bookings report. | `examples/ch30-security/security-gate-report.json`, synthetic allowed and denied cases. | A prohibited request is denied and the independent gate records its result without exposing sensitive contents. | Planned | Unverified | Not recorded in this tracker |
| 31 · Human Approval | Bind a scoped approval to the exact version of a recurring fleet release. | `harness/contracts/approval-record.schema.json`, `examples/ch31-human-approval/approval-cases.json`. | Valid approval proceeds through the gate. Missing, expired, revoked, or mismatched approval blocks it. | Planned | Unverified | Not recorded in this tracker |
| 32 · Audit Trails | Correlate `ACD-284` task, API/import work, permissions, checks, and human decisions. | `examples/ch32-audit-trails/audit-events.jsonl` and `release-timeline.md`. | A reader reconstructs the timeline. Ingesting the same event again preserves its identity. | Planned | Unverified | Not recorded in this tracker |
| 33 · Policies | Apply the fleet analytics data policy before an operation is allowed. | `examples/ch33-policies/fleet-analytics-policy.json` and `policy-decisions.json`. | Restricted input is denied, approved minimized input is accepted, and both decisions include the policy version. | Planned | Unverified | Not recorded in this tracker |
| 34 · Compliance | Map multi-location fleet booking requirements to controls, applicable checks, approval, and retained evidence. | `examples/ch34-compliance/control-matrix.md` and `evidence-manifest.json`. | Each applicable control has evidence. Removing required evidence blocks simulated release. | Planned | Unverified | Not recorded in this tracker |
| 35 · Productivity Metrics | Compare matched fleet-booking delivery runs using time to acceptance, rework, and cost. | `harness/metrics/`, `examples/ch35-productivity-metrics/accepted-outcomes.json` and `comparison-report.md`. | Measures can be recalculated from shared scope, acceptance criteria, and stated denominators. | Planned | Unverified | Not recorded in this tracker |

## M5 · Learn from evidence and govern changes · Chapters 36–45

**Milestone gate** — The Chapter 45 capstone reproduces the historical pattern, verifies affected consumers, replays the candidate, binds the decision to the tested revision, and traces rollback. Suggested checkpoint `companion/ch45`.

| Chapter | Development task | Artifacts | Milestone / completion check | Status | Verified revision | Evidence |
| --- | --- | --- | --- | --- | --- | --- |
| 36 · Static vs Adaptive Harnesses | Run the same fleet-limit evidence through the static workflow and the recommendation path. | `examples/ch36-static-vs-adaptive/` with common inputs and paired reports. | Both runs preserve the required checks. The adaptive run also presents a sourced proposal. | Planned | Unverified | Not recorded in this tracker |
| 37 · Harness Memory | Store the approved remediation for duplicate booking retries and implement scoped retrieval. | `harness/knowledge/`, `examples/ch37-harness-memory/memory-fixtures.json`. | Approved, relevant memory is available. Stale, pending, or out-of-scope entries are excluded. | Planned | Unverified | Not recorded in this tracker |
| 38 · Learning from Builds | Normalize recurring fleet build failures, retries, and successful reruns. | `examples/ch38-learning-from-builds/build-events.jsonl` and `build-learning-report.md`. | The report separates recurrence from infrastructure interruption and links a candidate to original records. | Planned | Unverified | Not recorded in this tracker |
| 39 · Learning from Reviews | Group verified review findings by signature, independent change, and disposition. | `examples/ch39-learning-from-reviews/review-findings.jsonl` and `review-learning-report.md`. | Duplicate comments are counted once per occurrence and recommended changes cite confirmed findings. | Planned | Unverified | Not recorded in this tracker |
| 40 · Learning from Pull Requests | Replay versioned fleet-endpoint PRs and summarize findings, rework, and clean comparisons. | `examples/ch40-learning-from-prs/pr-history.jsonl` and `cohort-report.md`. | The report reconstructs a PR timeline and uses an explicit eligible-change denominator. | Planned | Unverified | Not recorded in this tracker |
| 41 · Skill Evolution | Propose and replay a change to the Transactional Outbox Skill for `FleetBookingCreated`. | `examples/ch41-skill-evolution/` with baseline and candidate revisions, replay cases, and draft decision. | Results show what changed on previous misses and clean cases and identify the approver. | Planned | Unverified | Not recorded in this tracker |
| 42 · Prompt Evolution | Compare the feature-development Prompt with a candidate under the same cases and rubric. | `examples/ch42-prompt-evolution/paired-replay.json` and `evaluation-report.md`. | Baseline and candidate use the same inputs. The report shows acceptance and held-out results. | Planned | Unverified | Not recorded in this tracker |
| 43 · Instruction Evolution | Propose a scoped rule refinement for direct data access across service boundaries. | `examples/ch43-instruction-evolution/instruction-proposal.md` and `scope-checks.json`. | A conflicting or out-of-scope change is flagged. The proposal shows the applicable owner and gate. | Planned | Unverified | Not recorded in this tracker |
| 44 · Knowledge Graph | Trace `BookingConfirmed` versions to consumers, owners, and applicable contract checks. | `examples/ch44-knowledge-graph/dependencies.json`, subscription fixtures, and `impact-report.md`. | The lab distinguishes a verified dependency from a stale edge and identifies the consumers affected by `FleetAccountReference`. | Planned | Unverified | Not recorded in this tracker |
| 45 · Autonomous Improvement Engine | Run `AIE-045` across evidence correlation, dependency checks, candidate replay, human decision, simulated activation, and rollback. | `examples/ch45-improvement-engine/` with evidence bundle, replay manifest, decision, and rollback audit records. | The run reproduces two omissions across three comparable changes, exercises the six paired cases, blocks a stale approval, and traces the restored revision to the original evidence. | Planned | Unverified | Not recorded in this tracker |

## First issues to open

1. **M0 verification** — Resolve package access for the baseline run, execute the Booking smoke test, and record the verified revision and results.
2. **Chapter 8 Prompt lab** — Add the `ACD-BOOK-042` prompts, evidence matrix, fixture, and verifier. Link the lab from Chapter 8 after the positive and negative cases pass.
3. **Booking vertical slice refactor** — In a focused code issue, organize the existing Create and Get endpoints by feature and verify route, response, and persistence behavior. Track it alongside M1 and link it to the Chapter 15 implementation work it supports.

## Chapters 1-10 detailed artifact checklist

Detailed deliverables below retain the 22 November 2026 checklist and its historical baseline observations. They supplement the chapter tracker; repeated acceptance requirements carry the same meaning.

## Starting point and path conventions

The current companion application is a .NET 10 Booking service with direct application services, SQLite, five source projects, and two test projects. CQRS remains deferred by ADR 0002. The previous audit compiled the solution, passed its three existing tests, and exercised the basic HTTP contract. A later standard restore failed while accessing NuGet vulnerability metadata. Resolve normal restore connectivity before closing a clean-checkout checkpoint; do not treat cached validation as a clean restore or complete dependency-security assessment.

Paths in the tables are relative to `C:\AIHandbook\` unless a table states otherwise. These abbreviations keep the artifact tables readable:

| Prefix | Resolves to |
| --- | --- |
| `A/` | `alpha-car-detailing/` |
| `B/` | `alpha-car-detailing/src/Services/Booking/` |
| `UT/` | `alpha-car-detailing/tests/Services/Booking/AlphaCarDetailing.Booking.Domain.Tests/` |
| `IT/` | `alpha-car-detailing/tests/Services/Booking/AlphaCarDetailing.Booking.IntegrationTests/` |
| `L1/` through `L10/` | The corresponding `examples/chXX-<topic>/` directory named in each chapter below. |

**Existing** means the file is present, not that it fully meets the chapter's teaching goal. **New** means proposed work. **Update** means retain and improve an existing artifact. The minimum completion criteria below are implementation checkpoints adapted to the current code, not a claim that every enterprise example in a chapter is runnable by that point.

Use the existing `A/instructions/` and `A/skills/` as application-specific authority. Put shared Role contracts under `harness/roles/` and task Prompts under `prompts/tasks/booking/`. For Chapter 10, use the existing application `A/steering/` directory and explicitly reference it from application entry points. Do not introduce a competing `Search/` directory just to match an illustrative manuscript tree.

## Summary table

| Chapter | Development objective | Expected artifact package | Current position | Completion checkpoint |
| --- | --- | --- | --- | --- |
| 1 — The Evolution of Software Development | Establish a runnable starting point and learn to define a safe change. | Solution/configuration, business overview, local run guide; fleet-quota ownership, task, impact, ADR, and test-design package. | Runnable baseline exists; exercise evidence package is missing. | Start the API; verify health; document the quota scenario without claiming its absent controls exist. |
| 2 — Understanding AI Coding Agents | Perform discovery, agree a bounded plan, implement a small change, and retain evidence. | Reliable build/test scripts, agent workflow guide, completion record, and registration-number tests. | Scripts and basic tests exist; workflow/completion assets are missing. | A small agent-assisted change produces a focused diff, real test output, and an explicit review state. |
| 3 — Comparing AI Coding Platforms | Reuse the same task and standards across supported tools. | Thin platform entry points, one vendor-neutral task contract, task/permission comparison, and recorded observations. | Entry points exist; controlled comparison package is missing. | Claude-first workflow is demonstrated; other platforms are evaluated consistently or marked not run. |
| 4 — Enterprise AI Engineering | Make architecture, ownership, review, and delivery controls concrete. | Existing layered projects/ADRs; capability map, asset catalog, ownership/approval matrix, PR template, and correctly placed CI. | Layers/ADRs exist; operating-model artifacts and root application CI are incomplete. | Trace a Booking use case, identify owners and enforced controls, and show how a change reaches review. |
| 5 — Repository Discovery | Produce an evidence-backed map of the actual repository. | Discovery script, current repository map, dependency map, behavior trace, risk register, discovery report. | Discovery baseline exists, but several manuscript example services are absent. | Inventory matches the solution; each claim cites real source or is marked proposed/unknown. |
| 6 — Instructions | Turn standards into scoped, discoverable guidance with meaningful enforcement. | Instruction library, scoped entry points, validation mappings, stronger validators, architecture checks, and exception template. | Four Instruction files and an existence checker exist. | Instructions resolve consistently; a deliberate prohibited dependency fails an independent check. |
| 7 — Skills | Make recurring development procedures reusable and test them on the current application. | Eight improved Skills, catalog/governance/template, stronger Skill validator, deterministic unit/API tests. | Eight Skill files exist; their procedures are generic and application tests are sparse. | Execute a Skill with explicit inputs and evidence; missing prerequisites block rather than trigger invented infrastructure. |
| 8 — Prompts | Define task-specific requirements, scope, assumptions, and acceptance evidence. | Corporate fleet feature Prompt and supporting prompt pack, a runnable-baseline verification Prompt, fixtures, prerequisite/evidence matrices. | Shared task Prompt categories are empty. | Baseline task can run; full fleet Prompt reports missing dependencies and remains blocked for implementation. |
| 9 — Roles | Define responsibility, authority, outputs, and handoffs. | Seven Role contracts, invocation Prompts, handoff schema, boundary cases, sample reports, human decision record. | Shared Role directory is empty; application Roles directory is a placeholder. | A manual/replayed handoff is traceable and an invalid handoff fails; no automated multi-agent runner is claimed. |
| 10 — Steering Notes | Give application work an owned, temporary mission and controlled update process. | Active-note template, proposal template, explicit entry-point links, context snapshot, lifecycle/conflict fixtures and checker. | Application steering is a placeholder; the shared note still describes Chapter 1 editorial work. | A valid note applies; expired/conflicting/missing-owner notes block the lab; proposals never modify the active note automatically. |

## Chapter 1 — The Evolution of Software Development

Lab directory: `examples/ch01-baseline/` (`L1/`). This chapter's fleet-quota exercise can be completed as design and validation planning; a complete quota implementation is not required yet.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/AlphaCarDetailing.sln`, `A/global.json`, `A/Directory.Build.props`, `A/Directory.Packages.props`, `A/.editorconfig` | Existing; verify | Solution, .NET 10 SDK policy, target framework, nullable/warning conventions, centrally managed packages, formatting. | Run from `A/`; record the selected SDK and actual command results. |
| `B/AlphaCarDetailing.Booking.Api/Program.cs` and `appsettings.json` | Existing; verify | Composition root, local SQLite configuration, development Swagger, health routes. | API starts; `/health/live` returns 200. Explain what the health check does and does not test. |
| `A/docs/business/business-overview.md`, `A/docs/domain-overview.md`, `A/docs/architecture/architecture-vision.md` | Existing; update as needed | Actual business domain and current implementation boundary, separate from proposed enterprise services. | A reader can distinguish implemented Booking from candidate contexts. |
| `L1/README.md`, `L1/expected-results.json` | New | Reproducible startup steps, future-date sample request, disposable database guidance, expected HTTP results. | Create returns 201 Pending; readback returns 200 with the same ID. Expected results are not represented as observed evidence. |
| `L1/domain-ownership.md`, `L1/task-request.md`, `L1/change-impact.mmd` | New | Chapter exercise: who owns quota terms, reservation state, authorization; bounded agent request; affected API/domain/persistence/tests/telemetry. | Identify missing account, quota, idempotency, and authorization prerequisites explicitly. |
| `L1/architecture-options.md`, `L1/test-matrix.md`, `L1/pr-evidence-checklist.md` | New | ADR-format comparison of modular application versus separately deployed Booking; quota dimensions; active/cancelled state; last-slot concurrency; retry and tenant checks. | The exercise's limit of five active reservations is scoped to its fixture. Every requirement maps to proposed evidence; unrun checks remain unrun. |

Do not create quota, Fleet, or Identity implementations simply to make the introductory diagram look complete. The scenario is a design exercise until its prerequisites and implementation scope are accepted.

## Chapter 2 — Understanding AI Coding Agents

Lab directory: `examples/ch02-agent-workflow/` (`L2/`). Use a small executable change before attempting the chapter's larger inspection workflow.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/scripts/build.ps1`, `A/scripts/test.ps1` | Existing; update | Resolve the application solution relative to the script, propagate nonzero native command exits, stop after failed restore/build, support ordinary documented invocation. | Run from the app and repository root. A failed native command produces a failed script result rather than a successful completion message. |
| `A/scripts/verify-environment.ps1` | New | Report SDK selection, required local tools, solution existence, and prerequisites. Avoid printing credentials. | Missing prerequisite has a clear diagnostic; running at root still checks the app's SDK policy. |
| `A/docs/ai-development/agent-workflow.md` | New | Inspect → plan → bounded edit → build/test → review. Define which decisions remain with a human and what constitutes completion evidence. | Distinguish an agent suggestion from an executed command or approval. |
| `L2/inspect-task.md`, `L2/implementation-task.md`, `L2/completion-record-template.md` | New | Read-only discovery request, explicit edit scope, and a record for files inspected/changed, commands, exit codes, results, assumptions, skipped checks, and review status. | Discovery stays read-only; implementation starts with a concrete agreed scope. |
| `UT/VehicleRegistrationNumberTests.cs` | New | Exercise current behavior: trim/uppercase normalization, blank rejection, more-than-20-character rejection, and valid boundary length. No new business rule is implied. | Tests pass against the actual value object and distinguish accepted from rejected input. |
| `L2/inspection-prerequisites.md` | New | Map the manuscript's approved/missing/rejected inspection and cross-tenant cases onto the current code. Identify absent inspection model, lifecycle transition, account policy, and identity boundary. | No claim that inspection gating was implemented. Mark its implementation as deferred until those decisions/components exist. |

Keep real per-run logs and reports in ignored `build/chapter-development/ch02/<run-id>/`. Track the template, synthetic inputs, and expected outcomes in the lab directory.

## Chapter 3 — Comparing AI Coding Platforms

Lab directory: `examples/ch03-platform-comparison/` (`L3/`). Claude Code is the primary live path; installing or paying for all platforms is not a completion prerequisite.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/CLAUDE.md`, `A/AGENTS.md`, `A/.github/copilot-instructions.md` | Existing; align | Thin platform entry points that reference the same application standards and baseline. Document the root relative to which each path is resolved. | A platform entry point does not introduce conflicting architecture, CQRS, security, or testing rules. |
| `L3/task-contract.md` | New | One bounded task, explicit start revision, permitted files/tools, acceptance criteria, validation commands, and output format. The registration-number test task from Chapter 2 can be replayed against its recorded pre-change revision. | Each evaluated platform receives equivalent inputs and permission scope. Do not rerun against a checkout where the requested patch already exists. |
| `L3/claude-task.md`, `L3/copilot-task.md`, `L3/codex-task.md` | New | Small invocation adapters referencing the common task rather than copied business rules. | Compare the adapters to the same contract version. |
| `L3/evaluation-rubric.md`, `L3/comparison.md`, `L3/observations-template.json` | New | Observe inspected context, diff scope, executed checks, corrections, evidence quality, human effort, environment and tool/date/version details where available. | Report measured observations only. Mark unavailable platform runs as not executed; avoid invented scores. |
| `L3/platform-prerequisites.md` | New | Accounts/tools/permissions required for optional live runs; distinguish a recorded/replayed demonstration from current live execution. | A reader can complete the primary workflow without being told that an untested alternative passed. |

The manuscript's larger service-agreement examples are not a reason to generate every assumed service. Preserve their contract-design lessons in the task template and record missing prerequisites.

## Chapter 4 — Enterprise AI Engineering

Lab directory: `examples/ch04-enterprise-engineering/` (`L4/`). Retain the existing Clean Architecture baseline.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/src/BuildingBlocks/AlphaCarDetailing.BuildingBlocks.Domain/` | Existing; verify/refine | Entity, AggregateRoot, DomainException, IDomainEvent. Review the unnecessary direct native SQLite package reference in this Domain-level project. | Shared domain primitives have no HTTP/persistence behavior; runtime still works after any approved dependency cleanup. |
| `B/AlphaCarDetailing.Booking.Domain/` | Existing; verify/refine | Booking aggregate, BookingId, BookingStatus, registration value object, local BookingCreatedDomainEvent. | Domain business invariants remain independent of HTTP and EF Core. Review its direct native SQLite package reference. |
| `B/AlphaCarDetailing.Booking.Application/` | Existing; verify/refine | BookingService, request/DTO, IBookingService, IBookingRepository, dependency registration. | Direct service coordinates the use case; Application does not depend on Infrastructure/API. Review its native SQLite package reference. |
| `B/AlphaCarDetailing.Booking.Infrastructure/` | Existing; verify | BookingDbContext, mapping, repository implementation, SQLite registration. | A local database write/read round trip succeeds. Persistence packages belong in projects that require them. |
| `B/AlphaCarDetailing.Booking.Api/` | Existing; verify | Endpoints delegate to the use case, composition root, Problem Details mapping, local startup. | POST/GET and expected error paths remain compatible. Anonymous baseline access is documented as a local limitation, not production security. |
| `A/docs/adr/0001-use-clean-architecture.md`, `0002-defer-cqrs.md` | Existing; retain | Accepted boundaries and the decision to defer CQRS. | New work follows the accepted decision unless a later approved task changes it. |
| `L4/capability-map.mmd`, `L4/asset-catalog.md`, `L4/ownership-and-approvals.md` | New | Owners for Instructions/Skills/Prompts, architecture/security/product/review decisions, and enforced versus advisory controls. Include at least three examples of each asset type as existing, draft, or planned. | Owners and decision boundaries are explicit; planned assets are not counted as implemented controls. |
| `L4/delivery-workflow.md`, `L4/quality-evidence-matrix.md`, `L4/measurement-plan.md`, `L4/maturity-assessment.md` | New | Requirement-to-review/deployment design; future concurrency/idempotency/tenant/rollback checks; baseline delivery/quality measurements and next improvements. | Missing outbox, identity, deployment, or telemetry prerequisites are visible. No invented maturity score or productivity result. |
| `.github/pull_request_template.md`, `.github/workflows/alpha-car-detailing-ci.yml` | New/adapt | Reviewable summary/evidence/risks. Move/adapt the nested app workflow into this repository's root workflows, with app working directory, correct toolchain, build/tests, and relevant validators. | Review workflow paths and run the checks in its actual environment before declaring CI green. Local command success alone is not CI evidence. |

## Chapter 5 — Repository Discovery

Lab directory: `examples/ch05-repository-discovery/` (`L5/`). Discovery reports must describe the current checkout rather than reconstructing an illustrative diagram as if it already existed.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/scripts/discovery/list-projects.ps1` | Existing; extend if useful | List projects and optionally their declared references; exclude generated/IDE directories. | Matches the solution's actual project set at this checkpoint. Account for any architecture-test project added later. |
| `A/docs/repository-discovery/repository-map.md` | Existing; update | Actual application, shared assets, source/test roots, scripts, entry points, and ownership. | Every current path exists; future paths are explicitly proposed. |
| `A/docs/repository-discovery/build-and-test-guide.md` | Existing; update | Correct working directory/SDK, restore/build/test/startup, structural checks, local database, and known environment limitations. | Commands run as documented; failures retain their real outcomes. |
| `A/docs/repository-discovery/risk-and-unknowns-register.md` | Existing; update | Capacity, account/identity ownership, pricing, event publication, CQRS deferral, dependency/CI limitations. | Each unresolved fact has a question, impact, owner or decision needed, and disposition. |
| `L5/discovery-checklist.md`, `L5/discovery-report-template.md` | New | Scope, files inspected, facts/assumptions, dependency and execution paths, risks, decisions, tests, and implementation readiness. | A reviewer can reproduce the important claims from cited files/revision. |
| `L5/booking-flow.mmd`, `L5/dependency-map.json` | New | Actual flow: POST endpoint → BookingService → Booking.Create → repository → SQLite; response is Pending; event is stored only in the aggregate's in-memory list. | Do not draw authorization, a capacity service, an outbox worker, or broker publication as implemented components. |
| `L5/expected-inventory.json` | New | Expected projects/capabilities at a named checkpoint, with implemented/proposed/unknown classifications. | A missing mandatory path or unexpected dependency is detected; absent future services remain explicit gaps. |

## Chapter 6 — Instructions

Lab directory: `examples/ch06-instructions/` (`L6/`). Define applicable rules before implementing more features, and distinguish writing a rule from enforcing it.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/instructions/architecture.md`, `coding-standards.md`, `testing.md`, `skills.md` | Existing; improve | Owner, version/status/scope, precise rules, precedence and conflict behavior, expected evidence. Preserve direct application services initially. | No contradictions across the four documents or platform entry points. Governed edits receive the required review. |
| `A/instructions/api.md`, `security.md`, `event-driven.md`, `infrastructure.md` | New, scoped | Error/API contracts; security requirements; event/outbox requirements when integration publication is introduced; deployment requirements when deployment is in scope. Document absent prerequisites and scope. | Do not imply that documenting authentication, an outbox, or infrastructure implements it. Applicable unmet mandatory rules block the relevant work. |
| `B/AGENTS.md`, `A/tests/AGENTS.md` | New | Booking/test-specific guidance that specializes shared rules. Reference common sources instead of copying them. Add a thin scoped Claude entry point only where the chosen live workflow needs it. | Scoped guidance cannot silently weaken permanent standards. Verify actual platform loading separately from lab parsing. |
| `A/instructions/validation-map.md` | New | Stable rule IDs → applicable scope → enforcing command/check → expected evidence → gap status. Include architecture, compiler, API/testing, and future controls. | An existence-only check is never presented as proof that generated code obeys the rule. |
| `A/scripts/instructions/validate-instructions.ps1` | Existing; strengthen | Check required metadata/references and report missing or conflicting declarations, with proper exit status. | Valid fixture succeeds; missing owner/reference fails clearly. Text scanning is labeled a structural check. |
| `A/tests/Architecture/AlphaCarDetailing.Architecture.Tests/` | New | An architecture-test project added to the solution for real project/package dependency rules, including Domain/Application boundary restrictions. | Known misplaced SQLite references are resolved before claiming compliance. A deliberately prohibited dependency fixture is rejected by the checker. Do not leave a broken production reference in the solution. |
| `L6/instruction-resolution.md`, `L6/conflict-cases.json`, `L6/exception-template.md` | New | Scope-resolution examples, contradictory/ambiguous inputs, and exceptions with rule, owner, reason, scope, approver, expiry, and compensating controls. | The local exercise flags conflicts and incomplete exceptions rather than choosing whichever text is convenient. Synthetic approvals remain labeled fixtures. |

Do not introduce messaging or deployment infrastructure solely to exercise a future rule. Record the rule's applicability and missing prerequisite, and keep the current development scope explicit.

## Chapter 7 — Skills

Lab directory: `examples/ch07-skills/` (`L7/`). The eight existing Skills are a starting library. Most currently share generic steps; make each procedure specific to the engineering task it teaches.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/skills/catalog.md`, `governance.md`, `skill-template.md` | Existing; improve | Applicability, owner/version/status, inputs, dependencies, preconditions, procedure, outputs, checks, failure behavior, approval boundaries, completion evidence. | Catalog names match Skill metadata and the actual directory set. |
| `A/skills/add-domain-behavior/SKILL.md`, `add-domain-event/SKILL.md` | Existing; improve | Place/verify invariants and value objects; distinguish local event recording from integration publication. | Test a domain rule and recorded event; do not claim delivery to a broker. |
| `A/skills/add-application-service/SKILL.md`, `create-api-endpoint/SKILL.md` | Existing; improve | Direct use-case orchestration; endpoint precondition checks, request/response mapping, errors, delegation, and applicable authorization requirements. | No hidden CQRS adoption; missing operation/security prerequisite is reported before changes. |
| `A/skills/add-ef-core-entity/SKILL.md` | Existing; improve | EF mapping, repository behavior, provider-backed round trip, explicit schema-change boundaries. | Local persistence check passes; no shared database change is implied by a generated migration. |
| `A/skills/write-unit-tests/SKILL.md`, `write-integration-tests/SKILL.md`, `validate-change/SKILL.md` | Existing; improve | Relevant behavioral coverage, isolated database/time, real command outcomes and evidence, blocked/failed outcomes. | The procedure cannot declare completion based on an agent's prediction or a heading check. |
| `A/scripts/skills/validate-skills.ps1` | Existing; strengthen | Required headings plus metadata, reference/catalog consistency, and specific diagnostics. | Valid Skill passes; missing required input/precondition/validation metadata fails. This checks structure, not procedural correctness. |
| `UT/BookingTests.cs` | Existing; extend | Meaningful missing cases: empty customer/station, blank service, equal-to-now schedule, normalization, and retained creation/event behavior. Reuse Chapter 2 registration tests. | Domain tests cover accepted and rejected current behavior using controlled time. |
| `IT/Fixtures/BookingApiFactory.cs`, `IT/Fixtures/FixedTimeProvider.cs` | New | Per-test disposable SQLite database and fixed TimeProvider, with cleanup. | Tests do not write the developer's normal application database or depend on today's wall-clock date. |
| `IT/BookingApiTests.cs`, `IT/BookingReadTests.cs`, `IT/BookingValidationTests.cs` | Update/new | Retain POST 201 Pending, assert Location/readback, 404 missing resource, and 400 invalid input/schedule without persistence. | Run against real SQLite, repeat successfully, and verify database isolation. |
| `L7/skill-selection-cases.json`, `L7/skill-execution-record-template.md` | New | Task → chosen Skill/version/inputs → preconditions → changed files → checks/outcomes. Include an outbox task whose prerequisite is absent. | Runnable baseline exercise succeeds; unsupported integration task is blocked, not silently approximated. |

The chapter's enterprise sample names commands, CQRS, authorization, telemetry, and an outbox. Those are not the current baseline. Use the existing application-service Skill and record missing prerequisites. Add advanced Skills when their implementation milestone arrives, rather than relabeling the eight baseline Skills as full enterprise coverage.

## Chapter 8 — Prompts

Lab directory: `examples/ch08-prompts/` (`L8/`). The primary deliverable is a usable task contract and prompt set. A Prompt requesting a feature does not make absent dependencies available.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `prompts/tasks/booking/ACD-BOOK-042-add-corporate-fleet-booking.md` | New | Chapter feature: one account, 1–50 existing active fleet vehicles, one station/window/package, purchase-order reference, identity-derived account, server-side pricing, atomic outbox, compatibility and evidence requirements. Retain stable acceptance IDs. | All chapter acceptance criteria map to expected evidence; missing ownership/security/pricing/outbox prerequisites are explicit. |
| `prompts/tasks/booking/ACD-BOOK-042/` | New | Supporting task Prompts for API, domain behavior, integration event, EF persistence, authorization, observability, tests, architecture review, build repair, and PR preparation. Reference common Instructions/Skills instead of copying them. | Each has a bounded objective, inputs, preconditions, output, checks, and stop conditions. None grants authority to change governed assets or invent missing infrastructure. |
| `prompts/tasks/booking/ACD-BASE-001-verify-booking-contract.md` | New | A currently executable task: verify/create/read/rejection behavior of the single-booking baseline, inspect relevant code/tests, and report real outcomes. No fleet feature completion claim. | A live workflow can complete this task with existing prerequisites and a recorded revision. |
| `L8/prompt-catalog.md`, `L8/prerequisite-matrix.md` | New | Prompt/version/owner/scope and implemented/missing prerequisite inventory for the enterprise feature and runnable baseline task. | Clearly separate ready-to-run tasks from blocked implementation requests. |
| `L8/fixtures/valid-task.json`, `L8/fixtures/ambiguous-task.json`, `L8/fixtures/missing-prerequisite.json` | New | Synthetic requirements and defects: absent purchase-order requirement, unresolved ownership, missing authorization/outbox capability. Include 0/1/50/51 vehicle boundary expectations where applicable. | Incomplete input yields a specific question/blocker rather than fabricated assumptions. |
| `L8/acceptance-evidence-matrix.md`, `L8/review-checklist.md` | New | Acceptance ID → intended component → required test/review → evidence location → actual status. Review scope, architecture ownership, compatibility, PII exposure, and approval boundaries. | Proposed tests remain proposed; unavailable suites remain incomplete. Do not mark 1–50 fleet behavior verified from single-booking tests. |
| `L8/verify-prompt-fixtures.ps1` | New | A small deterministic lab checker for the declared fixture fields and expected classifications; return nonzero for an unexpected result. | Positive/negative fixtures work. Label its limits: it cannot judge every business ambiguity or guarantee that a model follows the Prompt. |

The 1–50 count is the Chapter 8 batch-size rule, not the Chapter 1 contract quota of five active reservations and not a universal fleet limit.

## Chapter 9 — Roles

Lab directory: `examples/ch09-roles/` (`L9/`). Define all seven Roles, then demonstrate the necessary subset through manual sessions or fixture replay. Automated orchestration and actual tool-permission enforcement arrive with the Harness implementation.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `harness/roles/lead-agent.md` | New | Interpret task, plan, sequence work, track risks/handoffs/blockers; no authority to redefine requirements, approve exceptions, merge, or deploy. | Incomplete evidence blocks the example handoff. |
| `harness/roles/architect-agent.md` | New | Assess boundaries/dependencies/contracts and propose architecture decisions; record decisions needing human authority. | Does not claim an AI recommendation is an approved ADR. |
| `harness/roles/developer-agent.md` | New | Implement within the agreed files/scope, use Skills, add tests, report evidence. | Cannot approve its own work or change permanent Instructions to make the task easier. |
| `harness/roles/reviewer-agent.md`, `security-reviewer.md` | New | Inspect an identified candidate; issue stable findings with severity/evidence/disposition. Security review addresses applicable trust/authorization/data issues. | Reports refer to actual code/fixtures; review does not silently repair and approve its own finding. |
| `harness/roles/validator-agent.md`, `evaluator-agent.md` | New | Validator obtains/checks executed evidence; Evaluator assesses requested business outcomes using a rubric. | Three passing baseline tests do not count as full fleet acceptance. Missing checks stay incomplete. |
| `harness/roles/catalog.md`, `authority-matrix.md` | New | Owner/version/inputs/outputs, advisory versus blocking responsibilities, permitted actions, escalation and human-only decisions. | Each output has a responsible Role; no AI Role approves consequential human decisions. |
| `prompts/roles/lead.md`, `architect.md`, `developer.md`, `reviewer.md`, `security-reviewer.md`, `validator.md`, `evaluator.md` | New | Thin invocation Prompts referencing the Role contract, task, repository revision, and expected output. | Role contract defines authority; invocation Prompt defines this run's task. |
| `harness/contracts/role-handoff.schema.json` | New | Task/run IDs, source/target Role, repository revision, input/context versions, artifact references, checks, unresolved findings, status. Approval fields reference actual records rather than accepting an agent's assertion as proof. | Required fields/enums are checked; separate semantic checks validate authority and candidate identity. |
| `L9/handoff.json`, `L9/fixtures/invalid-handoff.json`, `L9/verify-handoffs.ps1` | New | Valid handoff plus wrong-revision, missing-evidence, and unauthorized-action cases. | Expected valid case passes; invalid cases are rejected. Structured-message validation alone does not enforce read-only tools or process isolation. |
| `L9/sample-reports/`, `L9/human-decision-template.md` | New | Clearly labeled sample plan/developer/review/security/validation/evaluation reports and a separate human decision record. | Live reports cite observed evidence; examples are never presented as executed runs. |

Use `ACD-BASE-001` for an immediately executable demonstration. Keep the chapter's broader fleet-registration/driver/recurrence task as a separately scoped future fixture. It must not silently expand Chapter 8's one-time batch-booking contract.

## Chapter 10 — Steering Notes

Lab directory: `examples/ch10-steering-notes/` (`L10/`). The chapter's July 2026 mission is historical example data, not a current approval. Use fresh human-selected metadata for an active mission; retain fixed historical dates only in labeled lifecycle fixtures.

| Artifact | Status | Expected content or behavior | Verification |
| --- | --- | --- | --- |
| `A/steering/README.md` | Existing; update | Explain the canonical application mission location, owner, scope, lifecycle and discovery links. Map the manuscript's illustrative `Search/` location to this actual path. | No competing active mission is accidentally loaded from the handbook's editorial `harness/search/`. |
| `A/steering/steering-note.md` | New | Mission ID/version, Draft/Approved/Expired/Superseded status as applicable, named human owner, effective/review/expiry times, scope, non-goals, dependencies/risks, required outputs, stop conditions, retirement and verifiable approval reference. | No invented owner, approval, deadline or SLO. Draft/missing/expired approval blocks work requiring an approved mission. |
| `A/steering/proposed-steering-update-template.md` | New | Observation, evidence, current note/version, requested change, impact/risk and pending human decision. Create an actual proposal only when there is a real recommendation. | A proposal does not edit or supersede the active note automatically. |
| `A/AGENTS.md`, `A/CLAUDE.md`, `A/.github/copilot-instructions.md` | Existing; planned update | Explicitly point to the same application Steering Note and describe applicability, precedence, stale/conflicting context and human update ownership. | Verify the intended live workflow actually reads the file. Directory naming alone does not provide automatic loading. |
| `L10/scope-cases.json`, `L10/steering-context-template.json` | New | Cases for in-scope/out-of-scope work, a request to bypass permanent rules, valid/expired/missing-owner notes, and a changed version. Context captures note ID/version/hash, applicable scope and time of use. | Each case has a stated expected result and rationale. Pin context consistently across the manual Role handoff. |
| `L10/verify-steering-context.ps1` | New | Small lab checker for required metadata, scope declarations, explicit clock/expiry cases, version agreement, and the modeled conflict rules. | Valid fixture passes; expired/unauthorized scope fixtures fail. Do not describe this simple checker as a general natural-language policy engine. |
| `L10/README.md`, `L10/approval-checklist.md` | New | Walkthrough of scope selection, conflict escalation, proposal review, supersession, and retention. Include how to archive a completed mission. | Active-note checksum stays unchanged during proposal generation; only an attributable authorized update makes it effective. |

Do not silently replace `harness/search/steering-note.md` with application release data. It currently describes the handbook's editorial mission. Give the application its own scope and explicit context link.

## Cross-chapter alignment issues to resolve while reading

| Chapter material | Current repository / agreed baseline | Development treatment |
| --- | --- | --- |
| Chapter 1 uses five active reservations per fleet/station/local date. | No durable quota/idempotency implementation exists. | Preserve as a scoped requirement/design fixture. Do not infer that a passing creation test verifies it. |
| Chapter 2 inspects an inspection-gated government-fleet lifecycle. | No inspection aggregate, approval flow, tenant authorization or detailing transition exists. | Produce a discovery/prerequisite report; use a bounded existing behavior for the first live code change. |
| Chapters 3–6 sometimes show multiple services, workers, infrastructure, contracts and gates. | Current runnable app contains Booking only. | Record absent capabilities; do not invent paths, test outcomes or infrastructure. |
| Chapter 7's enterprise example assumes CQRS and advanced platform Skills. | ADR 0002 and application Instructions explicitly defer CQRS; eight baseline Skills exist. | Use direct application services now. Document the adaptation and implement advanced prerequisites later. |
| Chapter 8 scopes one-time batch booking for 1–50 existing fleet vehicles and uses `CorporateFleetBookingCreated`. | No corporate identity, pricing abstraction or outbox exists. | Keep the full task contract, classify blockers, and demonstrate Prompt execution using a baseline-compatible task. |
| Chapter 9 illustrates fleet creation, drivers and recurring schedules with other event names. | That scope differs from Chapter 8 and is not implemented. | Define Role contracts once; keep separate task IDs/contracts/fixtures. Do not combine scenario assumptions without a decision. |
| Chapter 10 shows `Search/steering-note.md` and expired July example dates. | `A/steering/` already exists; the shared root note is stale editorial context. | Propose `A/steering/steering-note.md` as the application path, link it explicitly, and use real metadata only when approved. |

These are implementation mappings and known alignment issues. This plan does not rewrite the manuscript or change accepted Instructions/Skills.

## What should exist after Chapter 10

| Deliverable | Expected state |
| --- | --- |
| Booking application | Existing .NET 10 service retained, current behavior protected, dependency placement reviewed, tests isolated and expanded. |
| Repeatable development checks | Correct working directories, native failure propagation, local build/test evidence, meaningful structural/architecture checks. Root CI is configured and its actual execution status is recorded. |
| Repository Intelligence | Discoverable application docs, current discovery evidence, scoped Instructions, governed Skills, task Prompts, Role contracts, and an owned application mission. |
| Reader labs | Ten documented exercises with tracked synthetic inputs/templates/expected results and clear revision/prerequisite information. Actual run evidence is separately identified. |
| Harness readiness | Inputs and contracts are ready for later orchestration. Automatic planning → coding → review → validation → evaluation is not yet implemented merely because these files exist. |

Use a verified baseline checkpoint after Chapters 1–7. Close Chapter 10 only when its own task-context checks pass; Chapter 11 still adds governed Knowledge Sources. Build the first executable shared Harness in Chapter 12 and refine its architecture and Role implementations in the following chapters.

## Completion record for every chapter

Each lab README should name the chapter, learning objective, start revision, required tools/account/environment, actual artifact paths, commands, expected results, common failures, limitations, and the verified revision when available. For each development session record changed files, checks run and exit codes, unexecuted/failed checks, decisions and outstanding blockers.

Track reusable source, fixtures, templates and expected outputs in Git. Put disposable databases, logs and actual run outputs under ignored `build/chapter-development/chXX/<run-id>/`; retain any release-quality evidence through the project's chosen durable evidence mechanism rather than relying on ignored local files alone. Do not create Git tags, commits or approval records simply to make the checklist appear complete.
