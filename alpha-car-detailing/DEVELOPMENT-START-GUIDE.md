# Alpha Car Detailing Development Start Guide

## Purpose

Use this guide as the implementation sequence for the Alpha Car Detailing code companion. It connects the business requirements, use cases, database schemas, service boundaries, repository artifacts, and the AI-assisted Harness workflow.

The current business requirements are the source of truth for business behavior and scope. Stable identifiers such as `UC-01.01`, `BR-01`, `CAP-01`, and `AT-01` must be carried into task Prompts, tests, review findings, and run evidence.

## Decisions to keep consistent

1. **Design ownership before tables.** The logical database model has separate schemas such as `customer`, `catalog`, `station`, `booking`, `ops`, `billing`, `payment`, `security`, `integration`, and `analytics`. A schema marks the owning business capability; it does not automatically require a separately deployed microservice.
2. **Use one SQL Server database initially, with logically separated schemas.** This is the current business-requirements decision. The older Booking scaffold uses EF Core with SQLite, so provider configuration, local setup, and persistence tests need an explicit migration decision before the new baseline is called current. Do not silently mix the two database plans.
3. **Start with one complete Booking use case.** Implement `UC-01.01` with seeded customer, vehicle, station, service, and staffing data. This validates the full development path while leaving master-data administration for its planned phases.
4. **Add business capabilities incrementally.** Do not generate every proposed microservice, table, endpoint, and workflow in one task. Create or extract a service when its ownership and use cases are ready, and keep its writes behind the owner boundary.
5. **Keep direct application services initially.** CQRS, a mediator, separate read stores, a broker, and distributed transactions are deferred until an implemented use case needs them and an ADR accepts the change.
6. **Security timing depends on exposure.** A trusted, isolated local prototype can use a development identity fixture. Add authentication and authorization before a shared environment or real customer/staff data is used; test resource scope on every protected operation.

## Logical build order

The data model can be designed across all business schemas first. Implementation follows executable use cases and their prerequisites. This avoids building a broad Customer microservice before proving the primary workflow, while still giving Customer ownership a clear schema and later service boundary.

| Milestone | Requirements and use cases | Domain/schema focus | First project or code slice | Completion evidence |
|---|---|---|---|---|
| M0 — Preserve and establish the baseline | Handbook Chapters 1–7; repository discovery | Existing solution, build rules, tests, Instructions, Skills | Recreate or verify solution and project structure; document chosen SQL Server development setup | Repository map; build/test/start commands; initial verified Git revision; known-issues list |
| M1 — Booking foundation | Phase 1: `UC-01.01` create individual booking; `UC-01.02` view; `UC-01.03` cancel/reschedule | `booking`; reference IDs from `customer`, `catalog`, `station` | `Booking.Api`, `Booking.Application`, `Booking.Domain`, `Booking.Infrastructure`; tests | Create/read/rejection tests; persistence/API integration evidence; no partial reservation on failure |
| M2 — Catalog and station configuration | Phase 2: `UC-02.01` package/price versions; `UC-02.02` configure station; `UC-02.03` discover services/availability | `catalog`, `station` | Add the owner module/projects only as the use cases need them; seed effective-dated configuration | Version and eligibility tests; availability response; existing Booking behavior retained |
| M3 — Customer and corporate account onboarding | Phase 3: `UC-03.01` activate corporate account; `UC-03.02` manage members/status; `UC-03.03` register individual customer | `customer`; `contract` prerequisites only where needed | Customer/Corporate Account API, Application, Domain, Infrastructure, and tests if implemented as a service | Ownership/membership tests; account status and authorization cases; migration and schema evidence |
| M4 — Fleet and vehicle management | Phase 4: `UC-04.01` register vehicle; `UC-04.02` maintain fleet/eligibility | `customer` vehicle, fleet, account-vehicle records | Fleet capability/service and tests when ownership warrants it | Normalized uniqueness, effective dates, account scope, and upcoming-booking impact tests |
| M5 — Corporate fleet booking | Phase 5: `UC-05.01` submit bulk booking; `UC-05.02` view/amend booking | `booking` plus customer/fleet references and seeded `contract` policy | Extend Booking with booking items and atomic allocation; do not duplicate Customer or Fleet tables in Booking | 1/50/51 vehicle boundaries; all-or-nothing outcome; idempotency; review and run evidence |
| M6 — Booking policies | Phase 6: `UC-06.01` eligibility; `UC-06.02` entitlement; `UC-06.03` credit/idempotency | `contract`, `billing`, `booking` | Add explicit validation/reservation components behind owner boundaries | Deterministic policy tests, concurrent request tests, duplicate request tests, rejection diagnostics |
| M7 — Capacity and staffing | Phase 7: `UC-07.01` publish capacity; `UC-07.02` allocate/release; `UC-07.03` disruption | `station`, `booking`, `ops` | Station Operations capability and Booking allocation integration | Capacity/concurrency tests; five simultaneous cars baseline; no overbooking; recovery evidence |
| M8 — Identity and authorization | Phase 8: `UC-08.01` authenticate; `UC-08.02` authorize | `security` and service-specific resource ownership | Integrate an identity provider; add policies to APIs and background workers | Authentication, account/station-scope, denial, and audit tests; do before external/shared use |
| M9 — Service execution | Phase 9: `UC-09.01` check-in; `UC-09.02` work; `UC-09.03` inspection/completion; `UC-09.04` no-show/decline | `ops`, with booking status changes | Station Operations API/worker/use cases and tests | State transition, separation-of-duties, actual occupancy, and duplicate completion tests |
| M10 — Contracts and pricing | Phase 10: `UC-10.01` agreement; `UC-10.02` price snapshot | `contract`, `catalog` | Contract/pricing owner capability and tests | Effective-date, approval, no-overlap, and historical price snapshot tests |
| M11 — Billing | Phase 11: `UC-11.01` retail charge/invoice; `UC-11.02` consolidated invoice; `UC-11.03` credit note | `billing` | Billing API/application/infrastructure and tests | Immutable posted records, reconciliation, duplicate event, and credit-note evidence |
| M12 — Payments | Phase 12: `UC-12.01` payment; `UC-12.02` refund; `UC-12.03` reconciliation | `payment` | Payment integration boundary and tests | Provider idempotency, allocation, approval, and reconciliation evidence; no real provider before controls |
| M13 — Notifications | Phase 13: `UC-13.01` communication; `UC-13.02` reminders/retries | `integration` | Outbox in the producing owner and a Notifications consumer/worker with its own inbox/delivery state | Booking unaffected by provider failure; retries, cancellation/reschedule, and duplicate-event tests |
| M14 — Reporting | Phase 14: `UC-14.01` operations dashboard; `UC-14.02` finance/utilization | `analytics` | Read-only projections or reporting component | Source reconciliation, scope tests, refresh timestamp, and stale-data behavior |
| M15 — Optional capabilities | Phase 15: loyalty, promotions, capacity suggestions | `promotion` and read models | Only create projects after the feature has an approved scope and acceptance criteria | Explicit opt-in requirements, owner, tests, and separate release decision |

The first concrete business slice is `UC-01.01`, even though full customer onboarding appears later. Use seeded development records with stable IDs. When `UC-03` is implemented, replace the seed-only path with customer/account management while preserving Booking's ownership of booking behavior.

## Project structure to grow into

Do not create all these projects before their milestone. This is the target shape, introduced as needed.

```text
alpha-car-detailing/
  AlphaCarDetailing.slnx
  global.json
  Directory.Build.props
  Directory.Packages.props
  src/
    BuildingBlocks/                 # Small technical primitives only
    Booking/
      AlphaCarDetailing.Booking.Api/
      AlphaCarDetailing.Booking.Application/
      AlphaCarDetailing.Booking.Domain/
      AlphaCarDetailing.Booking.Infrastructure/
    Customer/                     # Add at M3 if delivered as its own service
      AlphaCarDetailing.Customer.Api/
      AlphaCarDetailing.Customer.Application/
      AlphaCarDetailing.Customer.Domain/
      AlphaCarDetailing.Customer.Infrastructure/
    Fleet/                        # Add at M4 if separate ownership is justified
    StationOperations/            # Add for M2/M7/M9 capabilities
    Billing/                      # Add at M11
    Payments/                     # Add at M12
    Notifications/                # Add at M13
  tests/
    Booking/
      AlphaCarDetailing.Booking.UnitTests/
      AlphaCarDetailing.Booking.ComponentTests/
      AlphaCarDetailing.Booking.ArchitectureTests/
    System/
  database/
    migrations/                     # Versioned schema migrations, not ad-hoc startup creation
    seed/                           # Synthetic, repeatable development fixtures
  docs/
    requirements/                   # Approved requirements and decision references
    architecture/                   # Context map, data ownership, flows
    adr/                            # Accepted architecture decisions
    use-cases/                      # Implementation-ready use-case specifications
    repository-discovery/
  prompts/tasks/                    # Bounded implementation/review tasks
  skills/                           # Repeatable engineering procedures
  scripts/                          # Build, test, migration and verification entry points
  harness/                          # Run manifests, gates, roles and generated run evidence
```

For every service, preserve the dependency direction: `Domain` has no EF Core or ASP.NET dependency; `Application` coordinates the use case through ports; `Infrastructure` implements persistence/integration; `Api` maps HTTP and composes dependencies. In the first Booking slice, use feature folders such as `Features/Bookings/CreateBooking` and `Features/Bookings/GetBooking` in Application/API while keeping each layer in its own project.

## Database workflow for each domain

For a domain/schema and one use case, do these steps in order:

1. **Confirm ownership.** Name the business owner and identify which records it can create/update. Other contexts store identifiers or approved snapshots, not writable copies.
2. **Select requirements.** List applicable `UC`, `BR`, `CAP`, and `AT` IDs. Record unresolved questions as explicit assumptions or blockers.
3. **Draw the smallest data model.** Define entities, keys, relationships, status/lifecycle, uniqueness, effective dates, concurrency, retention, and sensitive-data classification needed by this use case only.
4. **Write an ADR or amend an existing one** when a decision changes a boundary, database provider, cross-schema transaction, or service deployment model.
5. **Create a versioned SQL Server migration.** Use explicit migrations and deterministic synthetic seed data. Avoid production schema changes through `EnsureCreated` at application startup.
6. **Implement domain behavior.** Put invariants and state transitions in the domain; add focused unit tests before wiring storage.
7. **Implement the application use case.** Direct service/use-case class, repository/transaction interfaces, stable result/error codes, and idempotency where the requirements require it.
8. **Implement persistence and API.** EF mapping and migration in Infrastructure; request/response and authorization at API boundaries. Do not let API or EF configuration own business rules.
9. **Add integration tests.** Run against SQL Server for constraints, transactions, concurrency, and migration behavior. A fast substitute provider is not evidence for those SQL Server properties.
10. **Review, validate, and record.** Capture changed files, exact commands, exit codes, test results, risks, and human disposition in the Harness run record.

### First Booking database slice

Use the [Phase 1 SQL Server model and verification guide](database/README.md) for the physical tables, use-case mapping, and migration commands.

For `UC-01.01`, start with the minimum `booking` records and references needed to create, persist, read, cancel, and reschedule one individual vehicle booking. Seed an active customer account, vehicle, station, compatible service, bay/staff availability, and trusted local actor. Keep ownership clear: Booking stores customer/vehicle/service/station identifiers and required booking snapshots; Customer, Catalog, and Station own their master data. Add capacity reservation in this first executable confirmation as required by the business baseline; do not build every later entitlement, credit, billing, or reporting table now.

The broader logical relational model in `alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md` is a target/reference model, not a requirement to create every table in the first migration.

## AI-assisted development loop for every use case

Use one bounded work item per use case or cohesive sub-slice. The Lead role coordinates; the Developer changes code; Reviewer inspects a fixed revision; Validator runs deterministic commands; Evaluator checks business acceptance. Human approval owns changes to requirements, architecture, security exceptions, merges, and release decisions.

1. **Discover:** read repository instructions, selected chapter, requirements, use case, ADRs, current project map, and relevant tests. Report observed state and conflicts before editing.
2. **Plan:** create a short file-level plan, acceptance-to-test matrix, prerequisites, and stop conditions. Ask for missing business decisions only when they block the slice.
3. **Implement:** make a small code change tied to stable requirement IDs; use the named Skill; write or update tests with the behavior.
4. **Validate:** run the documented formatting/build/unit/integration/architecture checks that apply. The Harness records actual tool outputs and nonzero results; it must not infer a pass.
5. **Review:** inspect diff, data ownership, security, migrations, error behavior, failure/retry paths, and test evidence against the same commit.
6. **Evaluate:** compare every acceptance criterion with evidence. Mark unmet or unrun items incomplete.
7. **Decide and checkpoint:** human approves the result; commit a focused change; update the roadmap and chapter-to-code tracker with revision and status.

A task Prompt should include: task ID and use case; source requirement revision; relevant `UC/BR/CAP/AT` identifiers; in-scope and out-of-scope behavior; affected projects; prerequisites; data ownership; expected files/artifacts; required checks; evidence locations; stop conditions; human decisions required.

Example task header:

```markdown
Task: ACD-BOOK-001 — Create an individual booking
Use case: UC-01.01
Requirements: BR-02, BR-06, BR-07, BR-16, CAP-01, AT-04, AT-12, AT-13
Start revision: <verified commit>
Scope: create and persist one booking for one eligible seeded vehicle
Out of scope: account onboarding, corporate fleet booking, billing, broker publication
Prerequisites: SQL Server local configuration; deterministic customer, vehicle,
station, service and staffed capacity fixtures
Expected evidence: domain tests, SQL Server/API integration tests, migration result,
HTTP confirmation, retry and conflict evidence, review report
Stop if: requirements conflict, schema ownership is unclear, or a test cannot run
```

## Safe treatment of the existing `src` tree

The existing path is accessible and contains a real partial Booking implementation: four Booking layer projects, a shared Domain building-block project, EF Core/SQLite configuration, endpoint/application/domain files, a local SQLite database, and generated `bin`/`obj` output. It is not an empty folder. Its current booking model is only a small baseline; it does not implement the complete requirements (for example bulk corporate booking, full capacity allocation, contracts, account onboarding, outbox delivery, or the wider operational/financial flows).

Before replacing source files:

1. Review `git status` and preserve/commit any wanted work. The requirements document currently has uncommitted status in the repository, so keep it safe.
2. Keep the project-level `AGENTS.md`, Instructions, Skills, prompts, roles, docs, ADRs, scripts, and Harness assets unless a separate review identifies a specific obsolete file.
3. Decide and document the SQLite-to-SQL Server transition. The current requirements choose SQL Server with logical schemas; the old scaffold's `EnsureCreated`/SQLite setup does not meet that database plan.
4. Replace only the implementation and generated local data that the approved rebuild scope names. Preserve or export any local data first. Remove generated `bin`/`obj` only as part of the chosen cleanup; do not treat those folders as source.
5. Recreate in small increments and keep a verified checkpoint after solution skeleton, first migration, first domain rule, first use case, and first API integration test.

Do not delete `src` as part of this guide. When ready, perform a reviewed, explicitly scoped reset so the Harness and engineering knowledge remain available to build and validate the complete example.

## Ready-to-start checklist

- [ ] Current repository revision and working tree recorded.
- [ ] Business requirements version and first acceptance IDs identified.
- [ ] Existing solution inspected; current code and gaps recorded.
- [ ] SQL Server versus legacy SQLite decision recorded in an ADR and setup instructions.
- [ ] First scope limited to `UC-01.01`, with seeded reference data and an end-to-end test path.
- [ ] First migration and local database setup are repeatable.
- [ ] AI task Prompt names in-scope files, requirements, checks, evidence, and stop conditions.
- [ ] Harness run records actual commands/results and preserves failed outcomes.
- [ ] Human review accepts the change before the next use case begins.

## Service and endpoint implementation index

These are proposed HTTP contracts for the use cases in section 8 of the business requirements. Each path below has the prefix `/api`. Implement the rows in milestone order above. A service name identifies the owner even while several modules share a process and SQL Server database. Resolve account and station access from the authenticated caller on every scoped route.

| Owner | Use case | Proposed endpoints or internal operation |
|---|---|---|
| Booking | UC-01.01 Create individual booking | `POST /bookings` with an idempotency key. Accept vehicle, station, package and requested window. Resolve the customer from the local actor, calculate price and reserve capacity atomically. Return 201 with booking ID and confirmed appointment. |
| Booking | UC-01.02 View appointment | `GET /bookings/{id}` returns the authorized booking and its vehicle timetable. |
| Booking | UC-01.03 Cancel or reschedule | `POST /bookings/{id}/items/{itemId}/cancellations` or `POST /bookings/{id}/items/{itemId}/reschedules`. Preserve the old slot if replacement fails. |
| Station Operations (catalog) | UC-02.01 Manage packages and prices | `POST /services`, `POST /services/{id}/versions`, `POST /services/{id}/prices` |
| Station Operations | UC-02.02 Configure station | `POST /stations`, `PUT /stations/{id}/hours`, `PUT /stations/{id}/bays/{bayId}`, `PUT /stations/{id}/services/{serviceId}` |
| Station Operations | UC-02.03 Discover options | `GET /stations/{id}/services`, `GET /stations/{id}/availability` for a service, date and vehicle type. Booking rechecks availability at commit. |
| Corporate Account | UC-03.01 Register and activate organization | `POST /corporate-accounts`, `POST /corporate-accounts/{id}/activations` |
| Corporate Account | UC-03.02 Manage members and status | `PUT /accounts/{id}/members/{personId}`, `PATCH /accounts/{id}/status` |
| Corporate Account | UC-03.03 Register individual | `POST /individual-accounts` |
| Fleet | UC-04.01 Register vehicle | `POST /accounts/{id}/vehicles` associates a normalized physical vehicle identity with an account. |
| Fleet | UC-04.02 Manage fleet eligibility | `POST /accounts/{id}/fleets`, `PATCH /accounts/{id}/vehicles/{vehicleId}`, `POST /accounts/{id}/vehicle-imports` |
| Booking | UC-05.01 Submit corporate booking | `POST /fleet-bookings` accepts 1–50 distinct vehicles and commits the whole allocation atomically. |
| Booking | UC-05.02 View and amend fleet booking | Reuse the booking detail and item amendment routes in UC-01.02–03 with fleet scope checks. |
| Corporate Account, Booking and Billing | UC-06.01–03 Validate eligibility, reserve entitlement, enforce credit and deduplicate | Internal operations invoked by Booking confirmation. Account evaluates the agreement and maintains quota, Billing reserves credit, Booking owns the request key. Run owner operations inside the shared transaction. |
| Station Operations | UC-07.01 Publish staffed capacity | `PUT /stations/{id}/capacity-calendar/{date}` |
| Booking | UC-07.02 Allocate or release slots | Internal allocator invoked by confirmation, cancellation and reschedule in the same transaction as the booking change. |
| Station Operations | UC-07.03 Handle disruption | `POST /stations/{id}/disruptions`, `GET /disruptions/{id}/impacted-appointments`, `POST /disruptions/{id}/resolutions` |
| Identity and access | UC-08.01 Authenticate | Use the configured identity provider's sign-in and token endpoints. Each API validates its access token. |
| Identity and access | UC-08.02 Authorize and manage grants | `POST /role-grants`, `DELETE /role-grants/{id}`. Each service enforces resource scope locally. |
| Station Operations | UC-09.01 Check in | `POST /check-ins` references a reserved booking item. Walk-ins first use the Booking capacity workflow. |
| Station Operations | UC-09.02 Assign and perform work | `POST /work-orders/{id}/assignments`, `POST /work-orders/{id}/starts`, `PATCH /work-orders/{id}/tasks/{taskId}` |
| Station Operations | UC-09.03 Inspect, complete and release | `POST /work-orders/{id}/inspections`, `POST /work-orders/{id}/completions`, `POST /work-orders/{id}/handovers` |
| Station Operations and Booking | UC-09.04 No-show or decline | `POST /station-appointments/{itemId}/outcomes`. Record the reason and coordinate Booking's release of unused reservations. |
| Corporate Account | UC-10.01 Manage agreements | `POST /contracts`, `POST /contracts/{id}/approvals`, `POST /contracts/{id}/renewals` |
| Catalog and Corporate Account with Booking | UC-10.02 Calculate price | `POST /booking-quotes` provides a preview. Booking persists item price and duration snapshots at confirmation. |
| Billing | UC-11.01 Post retail charge and invoice | Consume service completion once per item. `POST /retail-invoices` issues an invoice against eligible charges. |
| Billing | UC-11.02 Consolidate corporate charges | `POST /corporate-invoice-runs`, `GET /invoices/{id}` |
| Billing | UC-11.03 Correct invoice | `POST /invoices/{id}/credit-notes` |
| Payment | UC-12.01 Record and allocate receipts | `POST /payments`, `POST /payments/{id}/allocations` |
| Payment | UC-12.02 Refund | `POST /payments/{id}/refunds`, `POST /refunds/{id}/approvals`. Submit approved requests through the provider adapter. |
| Payment | UC-12.03 Reconcile | `POST /payment-reconciliations`, `GET /payment-reconciliations/{id}` |
| Notification | UC-13.01 Send communications | Worker consumes booking and invoice events, deduplicates them and records delivery attempts. |
| Notification | UC-13.02 Remind and retry | Scheduled worker checks current appointment revision. `POST /notification-deliveries/{id}/retries` supports authorized manual retry. |
| Reporting | UC-14.01 Operational dashboard | `GET /reports/station-operations` with permitted station, region and date filters. |
| Reporting | UC-14.02 Finance and utilization | `GET /reports/receivables`, `GET /reports/contract-utilization` |
| Optional loyalty module | UC-15.01 Award and redeem | Consume settled eligible service events. `POST /loyalty/redemptions` requests a reward. |
| Optional promotions module | UC-15.02 Manage offers | `POST /promotions`, `POST /promotions/{id}/activations`. Apply eligible discounts through quoting. |
| Station Operations and Reporting | UC-15.03 Suggest capacity and forecast | `GET /availability-alternatives`, `GET /reports/demand-forecast` |

### First development session

1. Scaffold only the four Booking projects shown above, a Booking domain test project and an integration test project. Reference Domain from Application, Application from Infrastructure, and Application and Infrastructure from API.
2. Add a SQL Server migration and repeatable development seed for one individual customer and actor, an associated eligible vehicle, a station with hours, a versioned service and price, and compatible staffed bays. Use fixed identifiers and a controlled clock for the exercise.
3. Build the first endpoint through a direct application service. In one transaction save the booking header, one item, its price snapshot, bay reservation, contiguous 15-minute slots, status history and idempotency result.
4. Demonstrate one successful confirmation, a retry returning the original result, and a competing request that cannot reuse the occupied slot. Record the HTTP and database results against the same revision. The separate read and amendment use cases follow this checkpoint.
