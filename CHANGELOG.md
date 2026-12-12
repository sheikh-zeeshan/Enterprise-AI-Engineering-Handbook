# Changelog

All notable changes to the Enterprise AI Engineering Handbook will be documented in this file.

The project follows the principles of [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and intends to use semantic versioning for published releases.

## [Unreleased]

### Added

- Markdown maintenance guide in the root README covering document ownership, update triggers and related files to check.
- Shared chapter diagram export pipeline, generated Mermaid sources and SVGs, hash-based asset validation, and publication Markdown with SVG references.

- Chapter 55, Enterprise Harness Fleet, covering team-owned Harnesses, the Fleet control plane, Population, isolated execution, evidence and approvals, safe recovery, contextualized Metrics and costs, governed learning, and staged version rollout, with six diagrams and a synthetic management lab.
- Chapter 54, AI-Assisted Development, integrating repository context, governed agent responsibilities, deterministic validation, Human Approval, protected delivery, operational evidence, and learning through the corporate fleet booking scenario, with six workflow diagrams and a bounded Booking contract-test example.
- Chapter 53, CI/CD, covering protected integration, deterministic gates, immutable artifacts, environment promotion, Kubernetes rollout, compatible migrations, release evidence, recovery, and bounded AI assistance in Alpha Car Detailing, with six delivery diagrams.
- Chapter 52, Observability, covering correlated telemetry, durable business evidence, .NET instrumentation, asynchronous context, service and journey indicators, actionable alerts, Kubernetes, and evidence-based AI troubleshooting in Alpha Car Detailing.
- Chapter 51, Security, covering end-to-end application security, corporate account and fleet authorization, workload and event boundaries, credential lifecycle, infrastructure controls, security verification, incident response, and Human Approval in Alpha Car Detailing.
- Chapter 50, Event-Driven Architecture, covering producer-owned contracts, reliable publication and consumption, recovery, schema evolution, security, and governance in the Alpha Car Detailing case study.
- Repository starter structure for book content, diagrams, templates, examples, the Alpha Car Detailing reference system, prompts, skills, harness assets, references, and publication builds.
- Initial `README.md`, contribution guide, roadmap, and editorial style guide.
- Placeholder files that preserve required empty directories in Git.
- Initial authoring templates and repository hygiene configuration.

### Changed

- Consolidated root Markdown from fourteen files to README, CONTRIBUTING, CHANGELOG and ROADMAP. Combined the chapter delivery plan, tracker and artifact checklist under docs/plans; moved business and architecture documentation beside the application; retained the November audit and root Chapter 46 as historical records.
- Removed duplicate root start-guide and repository-discovery copies, updated references outside book/ and planning/, and retained the December development plan as a separate draft. No business or architecture decisions changed.

### Fixed

- None.

### Security

- None.
