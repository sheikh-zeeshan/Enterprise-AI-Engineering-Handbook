# First-session repository discovery

You are onboarding as a software engineer to the **Enterprise AI Engineering Handbook** repository. Assume you have no prior conversation history. Inspect the checkout available to you and brief the maintainer on what this project intends to achieve, how its parts fit together, what exists today, and where development should begin.

Work in discovery mode. Use read-only file inspection, search, and Git commands as available. Return your report in the conversation. Leave files, dependencies, databases, and repository state untouched. Report build and test commands you find as unexecuted unless you have actual execution evidence for the revision you inspected. If you cannot access the checkout, identify the missing access or files before drawing conclusions.

## What to investigate

1. **Establish the purpose.** Start with applicable repository instructions, the root README, the roadmap, and the editorial style guide. Identify the intended readers, their engineering problem, and what they should be able to do after following the handbook. Explain the relationship among the published chapters, the Alpha Car Detailing application, and the AI Engineering Harness. Check which practices are intended to work across coding agents and where the authors deliberately use a particular platform as an example.

2. **Map the checkout.** Inspect the top-level tree, the chapter index or chapter filenames, and the companion solution. Identify where to find handbook sources, business requirements, decisions, runnable code, tests, chapter examples, Prompts, Skills, Harness assets, and generated publication outputs. Group directories that serve the same purpose. Sample their contents so a placeholder, a worked example, and an executable component are described accurately.

3. **Recover the intended development sequence.** Read `alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md`, `alpha-car-detailing/DEVELOPMENT-START-GUIDE.md`, the chapter-to-code plan, and relevant architecture decision records (ADRs), where present. Identify the first implementation milestone, its first business use case, prerequisites, and expected evidence of completion. Verify what `UC-01.01` and `UC-05.01` mean in this checkout. Explain how the first delivery milestone relates to the corporate fleet booking scenario used throughout the book. Retain requirement and acceptance-test identifiers wherever the sources supply them.

4. **Trace one actual Booking flow.** Inspect the solution, project references, API startup and routes, application services, domain code, persistence configuration, and tests. Follow one existing request from its entry point to the business rule, storage operation, and observable outcome. Name real files, symbols, and a relevant test. Include one rejection path if present. If the path ends at a stub or an in-memory component, say where it ends. Compare this flow with the intended first use case and identify what work, if any, lies between them.

5. **Check architecture and local development.** Identify the declared SDK, project boundaries, dependencies, database provider selected by the checked-in startup configuration, and intended database ownership. Check decisions on Clean Architecture, direct application services, CQRS, service extraction, and eventing. Establish which apply now and which have a stated trigger for later adoption. Find the working directory, prerequisites, and commands for restore, build, test, and API startup. Inspect Docker, Compose, Dev Container, and IDE configuration if present. Distinguish repository-provided setup from a developer's possible choice of tools.

6. **Follow the engineering workflow.** Use Chapter 5 on Repository Discovery and relevant Harness chapters to interpret the repository's terminology. Explain how an engineer would take a requirement through Instructions, Skills, a task Prompt, a Steering Note, implementation, review, validation, and human approval. Check actual scripts, workflow definitions, and tests for the steps that run today. Identify the evidence a completed run should produce. A chapter describing a Validator Agent, or a script that exports diagrams, is insufficient evidence of an executable application-validation pipeline.

7. **Resolve conflicting claims.** Use business requirements and accepted decisions for intended behavior, project files and source for implementation, and run results for verified execution. Check status statements in the README, roadmap, trackers, and older discovery reports against the current checkout. In particular, verify the publication status, the database provider in the Booking scaffold versus the intended initial database, and the relationship between the chapter example and the delivery sequence. If sources disagree, cite both and explain the practical consequence. Leave genuinely unresolved decisions open.

## Report to the maintainer

Lead with a short answer to **“What are we building, for whom, and why?”** Then provide:

| Section | What to deliver |
|---|---|
| Repository map | A compact table of paths, purpose, and what a new contributor should read or run there. |
| Intent and current state | Compare the handbook, companion application, and Harness. For each, give the intended outcome, evidence present in the checkout, and the next documented milestone or gap. |
| Booking walkthrough | One concrete request trace with file paths and symbols, the business rule it enforces, persistence behavior, and test coverage. Explain its relationship to the first planned use case. |
| Developer quick start | A table of working directories, prerequisites, commands, and verification status. Identify any missing configuration needed to use a command. |
| Decisions and discrepancies | List the decisions that constrain early development, conflicting sources that could send a contributor down the wrong path, and the specific evidence or owner decision needed to resolve each material unknown. |
| Recommended starting point | Give the five most useful files to read in order and one bounded next development task. Tie the task to a requirement or documented milestone and say what evidence would demonstrate completion. |

Use repository-relative paths throughout and include the inspected revision if available. Support material claims with a file path plus a heading, symbol, or line number where useful. Mark an inference explicitly. Keep the report short enough for a first engineering handoff. A contributor should be able to find the code behind your explanation, understand the project's intended direction, and start the next conversation without repeating discovery.
