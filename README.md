# Enterprise AI Engineering Handbook

> A practical, enterprise-focused guide to AI-assisted software development with Claude Code, GitHub Copilot, OpenAI Codex, and future coding agents.

## Purpose

New contributors and AI agents can start with the [project handoff](PROJECT-CONTEXT.md) and check the [phase progress report](ROADMAP.md#delivery-snapshot) before choosing work.

This repository contains the source material, companion examples, reusable prompts, skills, governance assets, and automation harness for the **Enterprise AI Engineering Handbook**.

The handbook teaches durable **AI Engineering** practices rather than tool-specific prompt tricks. Claude Code is the primary implementation platform because it is the organization's selected development agent, while GitHub Copilot and OpenAI Codex are compared where their workflows materially differ.

## Audience

The handbook is written for software architects, senior developers, team leads, engineering managers, DevOps engineers, AI champions, and enterprise engineering teams. It assumes professional software-development experience and does not use toy examples.

## Running Example: Alpha Car Detailing

The companion system models a nationwide vehicle washing and detailing company serving:

- Walk-in customers
- Corporate fleets
- Government departments
- Insurance companies
- Rental companies

The example evolves throughout the handbook and demonstrates .NET 10, Clean Architecture, domain-driven design, microservices, event-driven architecture, Azure, Kubernetes, Docker, Event Hubs, Redis, SQL Server, JWT, Serilog, OpenTelemetry, GitHub Actions, and Azure DevOps.

## Repository Map

| Path | Purpose |
|---|---|
| `.github/` | Repository workflows and collaboration configuration |
| `docs/` | Consolidated plans, dated audits and historical archives |
| `book/` | Handbook chapters in publication order |
| `diagrams/` | Editable diagram sources and exported assets |
| `images/` | Screenshots and supporting publication images |
| `templates/` | Reusable authoring and review templates |
| `examples/` | Focused, chapter-specific technical examples |
| `alpha-car-detailing/` | Companion application, business requirements and engineering guidance |
| `prompts/` | Task prompts and role-specific prompt assets |
| `skills/` | Reusable AI engineering workflows |
| `harness/` | Scripts and planned roles, population, metrics, knowledge and tests; mission context under search/ |
| `references/` | Approved references and source notes |
| `build/` | Generated publication outputs; not authoritative source |

## Markdown maintenance guide

Use this index when adding, moving or updating a Markdown file. For a change to a business rule, start with the requirements and its rule ID. For a change to working software, start with the code, tests and instructions that reproduce the result. Record a proposed design in the draft or an architecture decision record (ADR), and update the delivery tracker when there is evidence for the checkpoint.

### Handbook and delivery

| File | Purpose | When and how to update |
|---|---|---|
| [README.md](README.md) | First stop for readers and the repository map. | When a maintained document moves or its role changes, update its link and guidance here. |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Authoring, review and contribution rules. | When the editorial or technical owner changes the workflow, revise the instructions and corresponding checklist. |
| [ROADMAP.md](ROADMAP.md) | Handbook publishing priorities and milestone scope. | Revise priorities when maintainers agree on a change. Record chapter verification in the chapter tracker. |
| [CHANGELOG.md](CHANGELOG.md) | History of notable handbook and repository changes. | Add a concise entry under Unreleased when a meaningful change lands. |
| [Chapter-to-code plan](docs/plans/chapter-to-code-plan.md) | Chapter deliverables, milestone gates, completion tracker and detailed Chapters 1–10 checklist. | When a lab changes, align its chapter row, checklist and gate. On completion, record the verified revision and evidence. |
| [December development draft](docs/plans/chapter-development-plan.md) | Alternative rebuild, application use cases and proposed chapter sequence through Chapter 55. | Revise alternatives here during review. Record the decision and affected checkpoints before carrying an accepted proposal into the delivery plan. |
| [November directory audit](docs/audits/2026-11-22-repository-directory-audit.md) and [archived Chapter 46](docs/archive/46-business-domain.md) | Dated verification evidence and the historical root chapter copy. | Preserve both snapshots. Record a fresh audit under its own date and make current domain changes in the maintained requirements or manuscript. |
| `book/*.md` and `planning/*.md` | Manuscript chapters and editorial guidance in `book/`, chapter outlines and planning material in `planning/`. | For an editorial change, align the chapter with its outline, style guide and chapter template. These folders are described at collection level. |
| [Diagram guide](diagrams/README.md) and [Chapter 52 source record](references/ch52-observability.md) | Diagram export procedure and sources supporting the observability chapter. | Update the guide when the export or validation procedure changes. When a cited claim changes, recheck its source and update the source record and review date. |

Markdown under `build/publication/` is generated. Edit the source chapter and regenerate the publication. Markdown shipped with third-party dependencies is maintained upstream.

### Shared templates, prompts and Harness

| File | Purpose | When and how to update |
|---|---|---|
| [Chapter template](templates/chapter-template.md) and [ADR template](templates/architecture-decision-record.md) | Starting structure for a new chapter or decision record. | When the required chapter sections or decision fields change, revise the corresponding template and check it against a representative document. |
| [Prompt template](templates/prompt-template.md) and [Skill template](templates/skill-template.md) | Fields for a task request and steps for a reusable engineering procedure. | Update the relevant template when authors need different inputs, acceptance checks or completion evidence across tasks. |
| [Prompt library](prompts/README.md) and [repository discovery prompt](prompts/tasks/repository-discovery.md) | Locating shared prompts and conducting read-only onboarding. | Update the library when prompt categories move. When discovery inputs, paths or expected findings change, revise the task and try it against the checkout. |
| [Shared Skill library](skills/README.md) | Scope and conventions for cross-project Skills. | Update when shared categories or authoring conventions change. Use the application catalog below for Booking procedures. |
| [Harness guide](harness/README.md) | Responsibilities of the shared workflow and its components. | When a runner, stage or evidence contract becomes available, document its location and distinguish operational features from planned ones. |
| [Editorial Steering Note](harness/search/steering-note.md) and [proposed steering update](harness/search/proposed-steering-update.md) | Human-owned handbook mission and the place to propose a revision. | Put the proposed change and its rationale in the proposal. Update the active note when its human owner authorizes the change. |

### Alpha Car Detailing application

| File | Purpose | When and how to update |
|---|---|---|
| [Application README](alpha-car-detailing/README.md), [roadmap](alpha-car-detailing/ROADMAP.md) and [changelog](alpha-car-detailing/CHANGELOG.md) | Application introduction, planned increments and delivered changes, respectively. | Refresh the introduction when onboarding changes, revise the roadmap when priorities change, and record delivered behavior in the app changelog. |
| [Code guide](alpha-car-detailing/README-code.md) and [chapter artifact guide](alpha-car-detailing/README-codeartifacts.md) | Overlapping descriptions of the runnable baseline, chapter artifacts and local setup. | When the SDK, commands, endpoints or chapter mapping changes, verify the example and check both guides for the same affected passage. |
| [Development start guide](alpha-car-detailing/DEVELOPMENT-START-GUIDE.md) | Orders application use cases by business dependency and identifies the expected tests and delivery artifacts. | When dependencies or the accepted implementation order change, revise the affected milestone and check its requirement IDs against the specification. |
| [Business requirements and logical model](alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md) | Proposed business baseline for rules, use cases, entities, capacity and acceptance criteria. | For a rule change, identify its ID and affected use cases, record its decision status, and align examples and acceptance criteria. Carry the accepted outcome into the start guide and tests. |
| [Business overview](alpha-car-detailing/docs/business/business-overview.md) and [domain overview](alpha-car-detailing/docs/domain-overview.md) | Business audience and initial Booking scope, and a wider map of domain capabilities. | Refresh the relevant summary when the service offering, vocabulary or capability boundaries change. Keep detailed rules in the requirements. |
| [Architecture vision](alpha-car-detailing/docs/architecture/architecture-vision.md) and [project structure proposal](alpha-car-detailing/docs/architecture/project-structure-and-architecture.md) | Starting architecture and proposed evolution of projects and boundaries. | Update the proposal as options develop. Update the vision when a decision changes the baseline and cite the applicable ADR. |
| [ADR 0001](alpha-car-detailing/docs/adr/0001-use-clean-architecture.md) and [ADR 0002](alpha-car-detailing/docs/adr/0002-defer-cqrs.md) | Decisions on Clean Architecture dependencies and deferring CQRS. | When revisiting either decision, document the context, alternatives and outcome in a successor ADR, then cross-reference the affected record. |
| [Repository map](alpha-car-detailing/docs/repository-discovery/repository-map.md), [build and test guide](alpha-car-detailing/docs/repository-discovery/build-and-test-guide.md) and [risk register](alpha-car-detailing/docs/repository-discovery/risk-and-unknowns-register.md) | Where the code lives, how to verify it, and which questions remain open. | Check moved paths against the solution, try revised commands from the documented directory, and update a risk’s status when evidence resolves it. |

### Application instructions and Skills

| File | Purpose | When and how to update |
|---|---|---|
| [AGENTS.md](alpha-car-detailing/AGENTS.md), [CLAUDE.md](alpha-car-detailing/CLAUDE.md) and [Copilot instructions](alpha-car-detailing/.github/copilot-instructions.md) | Shared agent entry point and platform-specific guidance. | When the baseline or required checks change, revise the shared instructions first and check that each platform points to the same rules. |
| [Architecture](alpha-car-detailing/instructions/architecture.md), [coding standards](alpha-car-detailing/instructions/coding-standards.md), [testing](alpha-car-detailing/instructions/testing.md) and [Skill authoring](alpha-car-detailing/instructions/skills.md) | Approved rules for dependencies, implementation, verification and writing Skills. | Change the file that owns the rule, involve its named owner, update its version as appropriate and run the instruction validator. |
| [Skill library](alpha-car-detailing/skills/README.md), [catalog](alpha-car-detailing/skills/catalog.md), [governance](alpha-car-detailing/skills/governance.md) and [app Skill template](alpha-car-detailing/skills/skill-template.md) | Library entry point, version/status inventory, review rules and starter format. | Update the catalog when a Skill changes version or status. Update governance and the template when the review process or required fields change. |
| [Add domain behavior](alpha-car-detailing/skills/add-domain-behavior/SKILL.md) and [add domain event](alpha-car-detailing/skills/add-domain-event/SKILL.md) | Implement an aggregate invariant or record a domain event. | When domain implementation conventions change, revise the affected procedure and its focused behavioral checks. |
| [Add application service](alpha-car-detailing/skills/add-application-service/SKILL.md), [create API endpoint](alpha-car-detailing/skills/create-api-endpoint/SKILL.md) and [add EF Core entity](alpha-car-detailing/skills/add-ef-core-entity/SKILL.md) | Implement a use case, expose it over HTTP or persist it. | When an accepted application, HTTP or persistence pattern changes, revise that Skill’s steps and verify them against the Booking slice. |
| [Write unit tests](alpha-car-detailing/skills/write-unit-tests/SKILL.md), [write integration tests](alpha-car-detailing/skills/write-integration-tests/SKILL.md) and [validate change](alpha-car-detailing/skills/validate-change/SKILL.md) | Test domain behavior, exercise integrated behavior, and collect completion evidence. | Update the affected procedure when fixtures, commands or evidence requirements change. Run its checks and the Skill validator, then align the catalog entry. |
| App [Harness](alpha-car-detailing/harness/README.md), [knowledge](alpha-car-detailing/knowledge/README.md), [prompts](alpha-car-detailing/prompts/README.md), [roles](alpha-car-detailing/roles/README.md) and [steering](alpha-car-detailing/steering/README.md) | Chapter 7 placeholders for application-specific assets. | When the first asset lands in a folder, replace its placeholder description with its scope, link and usage. Point to the shared library where the procedure is shared. |

## Core Model

```text
Instructions  -> persistent repository-wide engineering standards
Skills        -> reusable implementation workflows
Prompts       -> task-specific requests
Steering Note -> current mission, priorities, constraints, and acceptance criteria
Harness       -> orchestration, validation, evaluation, evidence, and feedback
```

A self-learning harness may recommend improvements to prompts, skills, or instructions, but it must never silently change engineering standards. Human approval is mandatory.

## Editorial Principles

- Enterprise engineering principles remain vendor-neutral.
- Claude-first examples are used where a concrete implementation is required.
- Copilot and Codex comparisons are included only where behavior or workflow differs.
- The frozen terminology in `book/00-editorial-style-guide.md` is mandatory.
- Every chapter follows the standard chapter template and review checklist.
- Diagrams, source code, commands, and claims must be reviewable and reproducible.

## Current Status

The changelog records manuscript additions through Chapter 55 and diagram tooling. The companion documentation describes a Chapter 7 Booking baseline; broader application and coding-Harness capabilities remain incremental work. Historical reports are dated evidence, not proof of current execution.

The December chapter-development draft remains a separate proposal. Documentation consolidation does not approve its stack changes or rebuild instructions.

See [ROADMAP.md](ROADMAP.md) for planned milestones and [CONTRIBUTING.md](CONTRIBUTING.md) before proposing changes.

## Local Setup

```powershell
cd C:\AIHandbook
git status
```

Author Markdown with a formatter and Markdown linter enabled. Generated DOCX and PDF files belong under `build/` and should not replace Markdown as the source of truth.

## License

Add or approve the repository license before external publication. Until then, treat the content as internal and all rights reserved.
