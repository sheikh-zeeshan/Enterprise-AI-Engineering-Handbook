---
name: create-api-endpoint
version: 1.0.0
owner: AI Engineering Team
status: approved
risk-level: low
---

# Create API Endpoint

For Phase 1, work from `alpha-car-detailing` in `src/Booking` and `tests/Booking`. Use the [SQL Server verification guide](../../docs/booking-contract.md) and run `.\AlphaBaseline.cmd build` followed by `.\scripts\verify-booking.ps1` on Windows with .NET 10 and LocalDB. Only Booking owns appointment writes. Use the integration test and API endpoint skills for business slices.

## Purpose
Add a focused HTTP endpoint that delegates business work to the Application layer.

## When to Use
Use when the current task explicitly requires this recurring engineering outcome.

## When Not to Use
Do not use for unrelated refactoring or architecture changes.

## Inputs
Task scope, repository evidence, applicable instructions, and acceptance expectations.

## Preconditions
Read `/AGENTS.md`, `/instructions/architecture.md`, and the nearest scoped instructions.

## Required Repository Discovery
Identify affected projects, dependencies, existing conventions, and tests.

## Applicable Instructions
- `/instructions/architecture.md`
- `/instructions/coding-standards.md`
- `/instructions/testing.md`

## Execution Steps
1. Inspect existing implementation patterns.
2. Make the smallest coherent change.
3. Preserve dependency direction.
4. Add or update tests.
5. Run repository validation.

## Expected Outputs
Endpoint mapping, request/response contract, error handling, and integration test.

## Validation Steps
Run `dotnet build` and the relevant `dotnet test` projects.

## Error Handling
Stop and report missing requirements or conflicting instructions rather than inventing behavior.

## Approval Requirements
Architecture or security-impacting changes require human approval.

## Completion Evidence
List changed files, commands executed, test results, assumptions, and remaining risks.

## Version History
- 1.0.0 — Initial approved version.
