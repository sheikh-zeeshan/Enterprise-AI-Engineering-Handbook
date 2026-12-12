# Alpha Car Detailing
## Business Requirements, Domain Model and Use Case Specification

**Companion project:** Enterprise AI Engineering Handbook  
**Document version:** 1.0 — proposed business baseline  
**Audience:** Business analysts, product owners, architects, developers, QA engineers and AI Engineering Harness maintainers  
**Implementation target:** .NET, SQL Server; one physical database with logically separated business schemas initially.

> **Status:** This document makes concrete business decisions for the fictional Alpha Car Detailing enterprise. The previously established business description, customer categories, corporate fleet scenario, workflow and 15-phase roadmap are retained. The user requested a maximum of 50 vehicles per corporate booking and a station capacity of five simultaneous cars; these are adopted as baseline requirements. Other numerical policies, prices, service durations, contract rules and operating procedures are proposed defaults for this sample business, not verified policies of a real company. They should be approved or changed through version-controlled requirements before production use.

## Contents

1. [Business overview](#1-business-overview)
2. [Customers, stakeholders and services](#2-customers-stakeholders-and-services)
3. [Complete business workflow](#3-complete-business-workflow)
4. [Business rules and decisions](#4-business-rules-and-decisions)
5. [Capacity and booking allocation](#5-capacity-and-booking-allocation)
6. [Logical relational data model](#6-logical-relational-data-model)
7. [Lifecycle and state transitions](#7-lifecycle-and-state-transitions)
8. [Development phases and detailed use cases](#8-development-phases-and-detailed-use-cases)
9. [Security, reporting and non-functional requirements](#9-security-reporting-and-non-functional-requirements)
10. [End-to-end example and acceptance scenarios](#10-end-to-end-example-and-acceptance-scenarios)
11. [Implementation boundaries and release roadmap](#11-implementation-boundaries-and-release-roadmap)
12. [Glossary and requirements governance](#12-glossary-and-requirements-governance)

---

# 1. Business overview

Alpha Car Detailing is a fictional nationwide vehicle washing, cleaning and detailing enterprise operating a network of company-managed service stations. Its customers include individuals, corporate fleets, government departments, insurance companies and rental companies. Its commercial purpose is to provide reliable vehicle care, use its facilities efficiently, earn revenue from individual transactions and recurring contracts, and deliver consistent service quality across branches.

Unlike a simple car wash appointment application, Alpha manages the entire relationship from customer registration, fleet registration and contractual entitlements to booking, resource reservation, physical service execution, inspection, invoicing, collection and business reporting. Corporate fleet booking is the principal enterprise scenario for the handbook.

## 1.1 Business model

| Model | Operating arrangement | Revenue |
|---|---|---|
| B2C | Individuals book one vehicle or arrive as walk-ins; choose a package and pay for completed work. | Per-service retail charges and add-ons. |
| B2B | A corporate or institutional account registers vehicles and authorizes fleet managers to book against a service agreement. | Negotiated rates, consolidated invoices and recurring service volume. |
| Government | Government departments use the corporate model, with approved users, agreements and any contractual purchase-order requirements. | Contract billing subject to agreed terms. |
| Rental and insurance | Organizations use the corporate model for eligible owned or managed vehicles; special contractual terms are represented explicitly. | Contract service charges; no insurance claims processing in baseline. |

## 1.2 Operating structure

Head office owns service standards, business configuration, contracts, central finance and reporting. Regional managers supervise stations; station managers schedule bays, staffing and service execution. Technicians perform work and quality inspectors verify it. Customers may use any station permitted by their contract, subject to availability.

```mermaid
flowchart TD
    H[Head office] --> R1[Region A]
    H --> R2[Region B]
    R1 --> S1[Station 01]
    R1 --> S2[Station 02]
    R2 --> S3[Station 03]
    S1 --> B1[Five simultaneous vehicle positions by default]
    S2 --> B2[Five simultaneous vehicle positions by default]
    S3 --> B3[Five simultaneous vehicle positions by default]
```

## 1.3 Business objectives and scope

| Objective | Measure |
|---|---|
| Increase throughput | Completed vehicle services per station per day |
| Prevent overbooking | Confirmed overlapping bay reservations above capacity: zero |
| Maintain service quality | First-pass inspection rate and rework rate |
| Control corporate entitlement | Unauthorized or over-limit confirmed bookings: zero |
| Improve collections | Outstanding and overdue receivables; days to collect |
| Improve customer experience | On-time starts, cancellations, no-shows and customer feedback |
| Support nationwide management | Comparable station, regional and enterprise operational reports |

**Included:** station and service catalog, registered customers and vehicles, account membership, contracts, booking and scheduling, capacity, check-in, work orders, inspections, invoices, payments, notifications and reporting. Walk-ins share the same booking and capacity process. Advanced features are optional later increments.

**Excluded from initial scope:** mechanical repairs, parts inventory and procurement, payroll, vehicle telematics, insurance claims adjudication, full general ledger, mobile detailing dispatch, franchise royalty accounting and cross-border taxation. Alpha may integrate with such systems later. The baseline uses PKR and Pakistan-local operating time for the fictional deployment; no claim is made about applicable tax law.

# 2. Customers, stakeholders and services

## 2.1 Stakeholders

| Stakeholder | Responsibilities | Access boundary |
|---|---|---|
| Individual customer | Maintain profile/vehicles; book, cancel, view charges and receipts | Own records |
| Corporate account administrator | Maintain approved members, fleet and account settings | Own organization; cannot approve Alpha contracts |
| Fleet manager | Register/maintain permitted vehicles and request bookings | Own organization and assigned vehicle scope |
| Driver | Present assigned vehicle, view relevant appointment | Assigned booking/vehicle only |
| Station receptionist | Create walk-in bookings, check in vehicles, record arrival | Assigned station |
| Station manager | Manage capacity, station hours, exceptions and work | Assigned station(s) |
| Technician | Execute work and record service progress | Assigned work orders |
| Quality inspector | Record independent inspection and release decisions | Assigned station |
| Accounts officer | Generate invoices and record receipts | Authorized account/finance scope |
| Finance manager | Approve adjustments, refunds, credit terms and reconciliation | Finance scope |
| Regional manager | Review regional operations | Assigned region |
| Business administrator | Configure catalog, policy and station master data | Explicit administrative permission |
| Executive management | View consolidated performance | Reporting scope; not unrestricted edit access |
| System integration identity | Execute permitted background/event operations | Least-privilege service permissions |

## 2.2 Initial service catalog

Durations are reserved bay occupancy including routine cleanup/turnover. One booked vehicle occupies one compatible bay for its entire package, including the baseline inspection. A package may include multiple tasks; it remains a single capacity-bearing appointment. Add-ons requiring time must be incorporated into duration before confirmation. Prices are illustrative retail base rates before applicable configured taxes; corporate rates may differ.

| Code | Service | Duration | Base price (PKR) | Bay category |
|---|---|---:|---:|---|
| EXT | Exterior Wash | 30 min | 800 | Standard or detailing |
| INT | Interior Cleaning | 45 min | 1,000 | Standard or detailing |
| FULL | Full Car Wash | 60 min | 1,500 | Standard or detailing |
| PREM | Premium Detailing | 180 min | 6,000 | Detailing |
| WAX | Waxing and Polishing | 120 min | 3,000 | Detailing |
| UPH | Upholstery Cleaning | 90 min | 2,500 | Detailing |
| ENG | Engine Bay Cleaning | 45 min | 1,500 | Detailing; eligible vehicles only |
| FLEET | Fleet Standard Wash | 30 min | Contract rate | Standard or detailing |

Engine bay cleaning requires vehicle suitability, approved procedure and technician competence. Heavy trucks, hazardous loads and vehicles beyond a station's physical or safety capability are outside baseline; eligible vehicle categories are configurable. Baseline categories: sedan, hatchback, SUV and light van where station eligibility permits.

# 3. Complete business workflow

## 3.1 Business process

```mermaid
flowchart TD
    A[Customer registration] --> B{Corporate?}
    B -- Yes --> C[Activate account and agreement]
    C --> D[Register fleet and authorized users]
    B -- No --> E[Register individual vehicle]
    D --> F[Submit booking request]
    E --> F
    F --> G[Validate eligibility, limits, price and credit]
    G --> H{Valid?}
    H -- No --> X[Reject with reason or offer alternatives]
    H -- Yes --> I[Reserve capacity and entitlements]
    I --> J{All requested vehicles allocated?}
    J -- No --> X
    J -- Yes --> K[Confirm booking and notify]
    K --> L[Vehicle check-in]
    L --> M[Service work order]
    M --> N[Quality inspection]
    N -- Fail --> M
    N -- Pass --> O[Complete service]
    O --> P[Create billable charge]
    P --> Q[Invoice]
    Q --> R[Payment and allocation]
    R --> S[Reconciliation and reporting]
```

| Step | Business action | Actor / outcome | Primary data |
|---|---|---|---|
| 1 | Customer registration | Customer or staff establishes profile | CustomerAccount, Person |
| 2 | Corporate agreement | Alpha approves commercial terms | ServiceContract, ContractService, EntitlementPolicy |
| 3 | Fleet registration | Fleet administrator registers vehicles | Vehicle, AccountVehicle, Fleet |
| 4 | Booking request | Customer selects station, service, date and vehicle(s) | Booking, BookingItem |
| 5 | Validation | System checks membership, agreement, eligibility, quotas and credit | AccountMembership, ContractService, EntitlementReservation, CreditReservation |
| 6 | Capacity reservation | System allocates compatible bays and time blocks atomically | BayReservation, BayReservationSlot |
| 7 | Confirmation | Confirm booking and issue per-vehicle times | Booking, BookingStatusHistory, Notification |
| 8 | Vehicle check-in | Reception verifies appointment and condition | CheckIn |
| 9 | Service execution | Assign technician, start and record work | WorkOrder, WorkAssignment, WorkTask |
| 10 | Quality inspection | Inspector passes or requires rework | QualityInspection |
| 11 | Completion | Work is accepted and service delivery recorded | WorkOrder, BookingItem, EntitlementReservation, Charge |
| 12 | Invoicing | Retail immediate or corporate periodic billing | Invoice, InvoiceLine |
| 13 | Collection and reconciliation | Record and allocate receipts | Payment, PaymentAllocation, ReconciliationEntry |

## 3.2 Exception pathways

A rejected request must not leave capacity, quota or credit reserved. Cancellation releases unused capacity and entitlement, and applies any contractual fee. A no-show closes an unstarted item and releases remaining capacity; actual fees are separate charge records. Late arrivals are rescheduled only if feasible. Failed inspection creates rework, not a second billable service. Station closure triggers an impact list, customer contact and approved rescheduling or cancellation; it does not silently move bookings. Payment failure does not delete an invoice or duplicate a service charge.

# 4. Business rules and decisions

The following rules constitute a concrete baseline for implementation. Rule identifiers are stable and should be included in acceptance criteria and automated tests. Configurable rules have governed effective dates and audit history; previously confirmed commercial commitments retain their snapshots unless an approved amendment is made.

## 4.1 Customer, booking and contract policies

| ID | Decision / default | Enforcement |
|---|---|---|
| BR-01 | Corporate booking: 1–50 distinct vehicles maximum per booking. | Reject 0 or 51+; no duplicate vehicles within a booking. Split larger requests into separately validated bookings. |
| BR-02 | Retail booking: one vehicle per booking. | Individual requests with multiple vehicles are separate bookings. |
| BR-03 | One account, station and local service date per booking; one primary service package per booking item. | No multi-station or multi-day booking in baseline; vehicle service times may differ on that date. |
| BR-04 | Corporate confirmation is all-or-nothing at initial allocation. | No partial acceptance or hidden waitlist; return alternatives if any item fails. After confirmation individual items may be canceled or rescheduled. |
| BR-05 | Account, vehicle association and authorized actor must be active. Corporate contract must be approved, effective on service date and cover service/vehicle/station. | Validate at booking and eligibility again at check-in; suspend exceptions for review rather than silently changing price. |
| BR-06 | Booking horizon: today through 30 calendar days ahead inclusive; no past start. Standard online lead time 60 minutes. | Station staff may create immediate walk-ins only when capacity exists; same-day corporate bookings follow normal eligibility. |
| BR-07 | One vehicle cannot have overlapping active reservations anywhere in the network. | Enforce across stations; check conflicting intervals in the booking transaction. |
| BR-08 | Contract entitlement default: four eligible standard fleet washes per registered vehicle per calendar month; no rollover. | Contract-specific overrides allowed; premium services need separate entitlement/approval or explicitly unlimited paid service. |
| BR-09 | Reserve allowance against the scheduled service month upon confirmation; consume at successful completion. | Reserved + consumed units cannot exceed allowance; release on unstarted cancellation/no-show; move reservation atomically if date crosses a month. |
| BR-10 | Default maximum corporate credit exposure PKR 500,000 per credit account, configurable by finance. | Check existing unpaid issued invoices + unbilled posted charges + active credit reservations + requested exposure; do not double count converted reservations or charges. |
| BR-11 | Retail payment normally due upon service completion, before vehicle handover. Corporate invoice due 30 calendar days from issue date. | No automatic bypass; authorized finance exception with audit. |
| BR-12 | Corporate invoices grouped monthly by account, billing profile and currency (and contract/PO where contract requires). | Finance issues previous-month charges on first business day of following month; only completed/billable charge entries; late postings go into next cycle with original service date. |
| BR-13 | Contract agreement initial term 12 months, no automatic renewal by default. | Effective-from inclusive, effective-to exclusive; expiry stops new services outside validity. No overlapping approved contracts for the same account scope unless an explicit disambiguation rule is introduced. |
| BR-14 | Corporate contract pricing takes precedence over standard retail pricing. | Missing corporate service rate is an eligibility failure, not an implicit retail fallback. Price, duration, tax and currency snapshots persist at confirmation. |
| BR-15 | Baseline single currency PKR; money stored in decimal, not floating point. | Tax rate is configurable/effective-dated; default sample environment uses zero tax strictly as a non-production placeholder pending finance/legal configuration. |
| BR-16 | Booking client request carries a unique idempotency key scoped to account and operation. | Same key/same payload returns original result; same key/different payload rejects conflict. |
| BR-17 | No customer-created overbooking override. Staff cannot override physical capacity. | Manager may amend availability via approved station configuration only; active reservations require impact review first. |
| BR-18 | Corporate bookings may contain different eligible service packages per vehicle, but the initial UI may restrict all items to one package. | Domain supports item-level price and duration; each item independently validates eligibility. |
| BR-19 | Cancellation/reschedule cutoff: at least two hours before item start for free self-service changes. | At exactly two hours free; later changes require staff handling. Reschedule uses cancel-and-replace of item appointment atomically, preserving booking/item identity and history. |
| BR-20 | Late cancellation/no-show fee default: zero in initial release; contractual fees optional, only with explicit agreement and notice. | Record reason and separate fee charge if policy enabled; no wash entitlement consumed when no wash delivered. |
| BR-21 | Check-in permitted from 15 minutes before to 15 minutes after scheduled start. | After grace period, staff can reschedule if safe; unarrived item becomes no-show only after grace and recorded staff/system check. |
| BR-22 | No service start before verified check-in, technician assignment and safe bay occupancy. | No actual overlap on a bay or technician; no routine service work outside station hours. |
| BR-23 | Quality inspection required before successful completion; failed work must be reworked/reinspected. | No duplicate customer charge for correcting Alpha's service defect. Inspector must differ from the technician who performed the work in baseline. |
| BR-24 | Posted financial records cannot be deleted or edited destructively. | Corrections via credit notes, voids before issue, refunds or reversal ledger entries, with reason and authorization. |
| BR-25 | Customer notifications are asynchronous; booking success does not depend on SMS/email success. | Persist event/outbox with state change; retry deliveries independently. |
| BR-26 | Personal/corporate records are isolated by ownership and role. | Check account/station scope server-side on every protected request; audit privileged changes. |
| BR-27 | Booking amendments after confirmation preserve historical snapshots. | For price/service changes obtain customer approval and revalidate capacity, entitlement and credit; no silent repricing. |
| BR-28 | Corporate bulk booking arrival is scheduled per vehicle, not as 50 cars arriving simultaneously. | Provide timetable; on-site staging/parking is separate from service capacity and not guaranteed. |
| BR-29 | Vehicle condition at intake and damage concerns are recorded before work. | Unsafe or incompatible vehicle is declined/escalated; reason recorded; no service entitlement consumed without delivery. |
| BR-30 | Pricing precedence and entitlements are deterministic. | Contract-specific price and limit > approved default for contract template; no combining promotions with corporate rates unless expressly permitted. |

## 4.2 Station operating policies

| ID | Decision / default | Enforcement |
|---|---|---|
| CAP-01 | Default physical station capacity = 5 vehicles simultaneously, represented by five individually identified bays. | Each active reservation consumes one compatible bay; never treat 5 as a daily limit. |
| CAP-02 | Default bay mix = four standard bays + one detailing-capable bay; detailing bay can also host standard work. | Only detailing-capable bays may accept detailing-required services; total remains five. |
| CAP-03 | Default hours Monday–Sunday, 09:00–18:00 local time; five bays available for all open hours only if staffed. | Station manager can configure weekly hours, holidays, maintenance and staff coverage. |
| CAP-04 | Scheduling granularity = 15 minutes; all service durations rounded up to next 15-minute boundary. | Reserve contiguous blocks for full duration, including turnover; no bookings spanning closure. |
| CAP-05 | Capacity reflects available qualified staffing as well as physical bays. | Publish staffing coverage per bay/block; one staffed bay requires one available qualified technician position. Reduce available capacity when staffing is insufficient. |
| CAP-06 | Booking allocation uses earliest feasible contiguous interval at/after requested start, respecting latest acceptable finish and service date. | Corporate request includes scheduling window; tie-break by stable bay code, preferring standard bays for standard work to preserve specialist capacity. |
| CAP-07 | No customer-visible temporary hold in baseline. | Confirm reservation in one short database transaction; availability preview is not a guarantee. No indefinite draft capacity reservation. |
| CAP-08 | Scheduled completion does not automatically free actual occupied bay. | Track actual occupancy; delays trigger manager intervention and alternative assignments where feasible; cannot start two vehicles in same bay. |
| CAP-09 | Staff or customer cannot book a closed/maintenance block. | Planned closures check for affected confirmed bookings; manager must resolve before activation, or emergency closure marks impact and alerts. |
| CAP-10 | No multi-bay movement in normal appointment; rework or overrun requires an explicit operational extension or reassignment. | Record revised bay/actual intervals and conflicts; no hidden double allocation. |

# 5. Capacity and booking allocation

## 5.1 Capacity calculation

For each 15-minute block, the effective capacity is the count of open, service-compatible, staffed bays. A bay is unavailable if it is closed, has a maintenance block, has no staffed coverage or is already reserved for that interval. A service is feasible only if a single compatible bay is free for every block in its duration. The detailed availability query must not rely merely on the number of free bays at the first instant.

For a fully staffed default station open 09:00–18:00 with no closures:

- Physical simultaneous capacity: 5 cars.
- Open time: 9 hours = 36 fifteen-minute blocks per bay.
- Daily theoretical capacity: 180 bay-blocks = 45 bay-hours.
- For identical 30-minute standard washes: at most 90 vehicles per day (5 × 18).
- For identical 60-minute full washes: at most 45 vehicles per day (5 × 9).
- For detailing-only 180-minute work: at most three vehicles per day on the single detailing bay.

These are theoretical ceilings, not promised throughput. Real availability depends on staffing, existing reservations, service mix, breaks, actual overruns and closures.

## 5.2 Example: 50-vehicle corporate booking

All vehicles need 30-minute fleet washes. All five bays are compatible, staffed and free. Requested window is 09:00–14:00.

| Wave | Time | Bays in use | Vehicles |
|---:|---|---|---:|
| 1 | 09:00–09:30 | B01–B05 | 1–5 |
| 2 | 09:30–10:00 | B01–B05 | 6–10 |
| 3 | 10:00–10:30 | B01–B05 | 11–15 |
| 4 | 10:30–11:00 | B01–B05 | 16–20 |
| 5 | 11:00–11:30 | B01–B05 | 21–25 |
| 6 | 11:30–12:00 | B01–B05 | 26–30 |
| 7 | 12:00–12:30 | B01–B05 | 31–35 |
| 8 | 12:30–13:00 | B01–B05 | 36–40 |
| 9 | 13:00–13:30 | B01–B05 | 41–45 |
| 10 | 13:30–14:00 | B01–B05 | 46–50 |

Required capacity is 25 bay-hours. The booking contains 50 BookingItems, 50 active BayReservations and 100 active BayReservationSlots. Only five vehicles are scheduled simultaneously. If just one required block becomes unavailable and no alternative fits the window, reject the entire request and offer another window. For mixed service lengths, search for a feasible allocation across compatible bays; a greedy heuristic can miss a feasible arrangement, so a failed heuristic alone must not be reported as definitive unavailability. Use bounded backtracking/constraint search or return an explicit allocation-unresolved outcome if a computational bound is hit.

## 5.3 Concurrency and consistency

In the initial shared SQL Server database, confirm booking, slot reservation, entitlement and credit reservation within one ACID transaction. Acquire account/entitlement and station-date allocation locks in a documented consistent order, use proper isolation and unique constraints, and recheck conflicts before commit. A per-vehicle lock or equivalent serializable range check prevents overlapping reservations across stations. Lock every affected station/date and vehicle when rescheduling. Do not hold locks while making remote calls or sending notifications. Use a filtered unique index on active `(BayId, SlotStartUtc)` and active vehicle slot uniqueness to protect against races. If a concurrent request wins, replan within a bounded retry or reject without partial effects. Preview and confirmation are separate operations; a preview is informational only.

# 6. Logical relational data model

## 6.1 Design conventions

Use one SQL Server database initially, with schemas representing business ownership. This is a logical model, not generated SQL DDL. Every entity has `Id` as a primary key (GUID recommended for application-generated identifiers); names ending in `Id` are foreign keys to the named entity unless explicitly noted. Each mutable business table has `CreatedAtUtc`, `UpdatedAtUtc` and a SQL Server `rowversion` where concurrent writes matter. Transactional history/event tables are append-only with creation timestamp and actor reference where applicable. Optional columns are marked `?`; other columns are required unless conditional on a subtype or workflow state. Money: `decimal(19,4)` and ISO currency code; rounding to minor units at configured financial boundaries. Local service dates use `date`, intervals are stored as UTC `datetime2` with station timezone identifier. Quantities and durations are positive integers except signed ledger adjustments. Use `nvarchar` for textual fields, constrained code/status values and explicit lengths in physical design. Sensitive fields and payment-provider references require data classification and access restrictions.

The schemas below are ownership boundaries, not a mandate to deploy each as a microservice. Cross-schema FKs are acceptable in the initial shared database, while business writes go through the owning module/service. If later separated physically, replace cross-service FKs and transactions with validated identifiers, projections and orchestrated reservations/compensation. Never assume a distributed ACID transaction.

## 6.2 Schema ownership

| Schema | Business owner | Purpose |
|---|---|---|
| `customer` | Customer / corporate account | Individuals, organizations, membership, vehicles and fleet |
| `catalog` | Service catalog | Service definitions, vehicle types, price versions and requirements |
| `contract` | Corporate account | Agreements, service rules, scopes, entitlements and usage |
| `station` | Station operations | Regions, sites, bays, calendars, staffed availability |
| `booking` | Booking | Requests, vehicle appointments, capacity reservations and state |
| `ops` | Station operations | Check-in, work, technicians, inspections, actual occupancy |
| `billing` | Billing and finance | Credit, charge, invoice and adjustments |
| `payment` | Payment | Collection, allocation, refund and reconciliation |
| `security` | Identity/access | Identity references, roles, scopes and audit |
| `integration` | Notification/integration | Outbox, inbox, messages and delivery attempts |
| `analytics` | Reporting | Read-only views/projections and reporting refresh metadata |
| `promotion` | Advanced commercial capabilities | Loyalty and promotion policies, later |

## 6.3 Master data and customer domain

| Entity (schema.table) | Business purpose | Key fields (in addition to Id and common metadata) | Integrity / cardinality |
|---|---|---|---|
| `customer.Person` | Individual customer, driver or contact | FullName, Email?, Phone?, Status | Person can belong to many accounts; verified contact policy |
| `customer.CustomerAccount` | Account that owns bookings and invoices | AccountNumber, AccountType, DisplayName, PrimaryPersonId?, Status, BillingCurrency | Unique AccountNumber; account type individual/corporate; individual requires PrimaryPersonId |
| `customer.Organization` | Legal identity of corporate customer | CustomerAccountId, LegalName, RegistrationNumber?, OrganizationType, TaxNumber? | One per corporate account; no organization row for individual account |
| `customer.BillingProfile` | Billing contact and address snapshot source | CustomerAccountId, ProfileName, Address, BillingEmail, TaxIdentifier?, IsDefault, Status | One default active profile per account; multiple profiles allowed |
| `customer.AccountMembership` | Approved association to a customer account | CustomerAccountId, PersonId, MembershipType, Status, ValidFrom, ValidTo? | Unique active account/person relationship; permission grants stored separately |
| `catalog.VehicleType` | Vehicle classification | Code, Name, IsActive | Unique code |
| `customer.Vehicle` | Physical vehicle identity | RegistrationNumber, RegistrationJurisdiction, VIN?, VehicleTypeId, Make, Model, Year?, Color?, Status | Unique normalized registration + jurisdiction; VIN unique when reliable and present; history of registration changes required if plate reused |
| `customer.Fleet` | Group of corporate vehicles | CustomerAccountId, FleetCode, Name, Status | Unique code within account |
| `customer.AccountVehicle` | Effective-dated eligibility relationship | CustomerAccountId, VehicleId, FleetId?, RelationshipType, ValidFrom, ValidTo?, Status | No duplicate overlapping active association for same account/vehicle; fleet must belong to same account; supports managed vehicles across accounts with authorization |
| `customer.FleetMemberScope` | Optional fleet-specific access restriction | AccountMembershipId, FleetId | Unique membership/fleet; matching account |

## 6.4 Catalog, pricing and contracts

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `catalog.Service` | Stable service identity | ServiceCode, Name, Status | Unique ServiceCode |
| `catalog.ServiceVersion` | Effective-dated package definition | ServiceId, VersionNumber, ValidFrom, ValidTo?, DurationMinutes, RequiredBayType, Description, Status | Unique service/version; no overlapping active versions; duration divisible by 15 |
| `catalog.ServiceTask` | Standard tasks in a package | ServiceVersionId, TaskCode, Name, Sequence, IsRequired | Unique service version/task code |
| `catalog.ServiceVehicleType` | Eligible vehicle classes | ServiceVersionId, VehicleTypeId | Unique pair; explicit eligibility |
| `catalog.PriceVersion` | Effective-dated retail price | ServiceVersionId, VehicleTypeId, Currency, UnitPrice, TaxRate, ValidFrom, ValidTo?, Status | No overlapping active rate for same scope |
| `contract.ServiceContract` | Approved agreement | CustomerAccountId, ContractNumber, BillingProfileId, ValidFrom, ValidTo, Status, AllStationsAllowed, ApprovedByUserId?, ApprovedAtUtc?, PaymentTermDays, RequiresPurchaseOrder, InvoiceGrouping | Unique contract number; approved scopes cannot ambiguously overlap |
| `contract.ContractService` | Contract-specific package price | ServiceContractId, ServiceId, VehicleTypeId, UnitPrice, Currency, TaxRate, ValidFrom, ValidTo?, Status | Unique/nonoverlap per contract/service/type/date; missing price is rejection |
| `contract.ContractStation` | Allowed station | ServiceContractId, StationId | Unique pair; explicit allow list; contract flag `AllStationsAllowed` on ServiceContract if unrestricted |
| `contract.EntitlementPolicy` | Allowance scope and period | ServiceContractId, ServiceId, ScopeType, PeriodType, AllowedUnits?, IsUnlimited, EffectiveFrom, EffectiveTo? | Baseline per vehicle/calendar month; nonoverlap; unlimited only by explicit agreement |
| `contract.EntitlementBucket` | Serialized usage balance per period | EntitlementPolicyId, CustomerAccountId, VehicleId? (null for account scope), PeriodStart, PeriodEnd, AllowedUnits?, ReservedUnits, ConsumedUnits | Unique normalized scope key + period; counts nonnegative; reserved + consumed ≤ allowance unless unlimited |
| `contract.EntitlementReservation` | Unit allocation to vehicle booking item | EntitlementBucketId, BookingItemId, Units, Status, ReservedAtUtc, ReleasedAtUtc?, ConsumedAtUtc? | One active reservation per item/policy; state changes and bucket totals atomic |
| `contract.EntitlementLedger` | Immutable allowance movements | EntitlementBucketId, EntitlementReservationId, MovementType, ReservedDelta, ConsumedDelta, OccurredAtUtc, CorrelationId | Reconciles bucket totals; unique operation ID for retries |

Contract amendments create effective-dated versions of rates/policies, not changes to the historical booking snapshot. A contract's billing terms are snapshotted onto invoice at issue; mid-cycle amendments must not ambiguously affect already confirmed charges. Purchase order number (if required) must be captured at booking and carried to charges/invoice grouping.

## 6.5 Station and capacity domain

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `station.Region` | Geographic/operational grouping | RegionCode, Name, Status | Unique RegionCode |
| `station.Station` | Physical service site | RegionId, StationCode, Name, Address, TimeZoneId, Status | Unique StationCode; initial default 5 bays derived from bay rows |
| `station.Bay` | Single vehicle service position | StationId, BayCode, BayType, Status | Unique station/bay code; one vehicle at a time |
| `station.StationService` | Offered service | StationId, ServiceId, Status, EffectiveFrom, EffectiveTo? | No overlapping active offering for same station/service |
| `station.StationVehicleType` | Site vehicle eligibility | StationId, VehicleTypeId | Unique pair |
| `station.OpeningHours` | Normal operating schedule | StationId, DayOfWeek, LocalOpenTime, LocalCloseTime, EffectiveFrom, EffectiveTo? | Nonoverlapping local intervals; open < close; overnight excluded initially |
| `station.Closure` | Station or bay downtime | StationId, BayId?, StartUtc, EndUtc, Reason, Status, ApprovedByUserId? | Bay belongs to station; overlap impact reviewed |
| `station.BayStaffingBlock` | Published qualified coverage | BayId, StartUtc, EndUtc, TechnicianId, QualificationCode, Status | No overlapping active technician/bay coverage; 15-min alignment; qualified staff assignment |
| `station.CapacityImpact` | Review of booking disrupted by closure/staff change | ClosureId?, BayStaffingBlockId?, BookingItemId, Reason, Status, Resolution?, ResolvedByUserId? | Source required; track until resolved; no automatic displacement |

The available capacity read model combines opening hours, active bays, staffing, closures and active reservation slots. It is derived, not a manually maintained total. Seed five active bay rows and compatible staffing coverage in development. Real staffing capacity is not inferred merely from bay count.

## 6.6 Booking, reservation and status domain

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `booking.Booking` | Aggregate header | BookingNumber, CustomerAccountId, StationId, ServiceContractId?, BillingProfileId, RequestedByUserId, BookingType, Channel, ServiceLocalDate, RequestedStartUtc, LatestFinishUtc, PurchaseOrderNumber?, Status, Currency, QuotedTotal, Outcome? | Unique BookingNumber; individual=1 item, corporate=1–50; same station/account/date |
| `booking.BookingItem` | One vehicle appointment | BookingId, VehicleId, AccountVehicleId, ServiceVersionId, ContractServiceId?, ScheduledStartUtc?, ScheduledEndUtc?, DurationMinutes, UnitPriceSnapshot, TaxRateSnapshot, TaxAmountSnapshot, TotalSnapshot, Status | Unique BookingId/VehicleId; confirms with exactly one active reservation; matching account vehicle |
| `booking.BayReservation` | Scheduled occupancy | BookingItemId, BayId, StartUtc, EndUtc, Status, ReleasedAtUtc?, ReplacementOfId? (self-FK) | One active reservation per item; matching station; old version retained on reschedule |
| `booking.BayReservationSlot` | Contiguous physical capacity lock | BayReservationId, BayId, VehicleId, SlotStartUtc, IsActive | Filtered unique active BayId/SlotStartUtc and VehicleId/SlotStartUtc; each row covers 15 minutes; duplicated IDs must match parent/item |
| `booking.BookingStatusHistory` | Header and item status transitions | BookingId, BookingItemId?, FromStatus?, ToStatus, Reason?, ChangedByUserId?, ChangedAtUtc | Append-only; item belongs to booking |
| `booking.BookingChange` | Amendment / cancellation record | BookingId, BookingItemId?, ChangeType, OldSnapshot?, NewSnapshot?, Reason, ApprovedByUserId?, OccurredAtUtc | Append-only; changes to price require explicit approval |
| `booking.RequestDeduplication` | Idempotent API requests | CustomerAccountId, Operation, IdempotencyKey, PayloadHash, ResultCode, ResultBookingId?, StoredResult?, ExpiresAtUtc | Unique account/operation/key; persist success atomically with booking; default retention 90 days |

When an item is canceled, do not delete reservation records; deactivate future slot rows and retain history. Completed or no-show slots cease to be active after safe release, but actual occupancy is separately authoritative. Drafts may be saved without consuming capacity. A rejected request can be logged with sanitized reason; do not create a confirmed aggregate unless all items succeed.

## 6.7 Station execution and inspection domain

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `ops.Technician` | Service staff resource | EmployeeCode, PersonId, HomeStationId, Status | Unique EmployeeCode; assignment scope controlled |
| `ops.TechnicianQualification` | Allowed work skills | TechnicianId, QualificationCode, ValidFrom, ValidTo? | No overlap for same qualification; expiry validated |
| `ops.CheckIn` | Vehicle arrival and condition | BookingItemId, CheckedInByUserId, ArrivalUtc, Odometer?, ConditionNotes?, DamageReported, Status | One accepted check-in per item; rejected attempts may be audited separately |
| `ops.ConditionAttachment` | Intake photos/evidence metadata | CheckInId, StorageObjectKey, MediaType, CapturedAtUtc, Hash, RetentionUntilUtc | Secure external object storage, not public URL |
| `ops.WorkOrder` | Service execution record | BookingItemId, WorkOrderNumber, Status, ActualStartUtc?, ActualEndUtc?, CompletedByUserId?, CompletionNotes? | Unique item and work order number; no successful completion without passed inspection |
| `ops.WorkAssignment` | Technician assignment interval | WorkOrderId, TechnicianId, AssignedFromUtc, AssignedToUtc?, Status | Prevent concurrent active execution assignments for same technician |
| `ops.ActualBayOccupancy` | Real physical occupancy | WorkOrderId, BayId, OccupiedFromUtc, ReleasedAtUtc?, Status | At most one open occupancy per bay and work order; retain movement history |
| `ops.WorkTask` | Execution checklist | WorkOrderId, ServiceTaskId, Status, CompletedByUserId?, CompletedAtUtc?, Notes? | Unique task per work order; all mandatory tasks complete before inspection |
| `ops.QualityInspection` | Quality result / reinspection | WorkOrderId, AttemptNumber, InspectorUserId, InspectedAtUtc, Result, Findings?, CorrectiveAction? | Unique work order/attempt; required pass after latest rework |
| `ops.Handover` | Vehicle release confirmation | WorkOrderId, ReleasedByUserId, ReleasedAtUtc, RecipientName, PaymentExceptionApprovalId? (audit reference) | At most one handover; completed work and retail payment or authorized exception |

## 6.8 Billing and payment domain

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `billing.CreditAccount` | Corporate credit setting | CustomerAccountId, CreditLimit, Currency, Status, ApprovedByUserId | Unique account/currency; credit exposure serialized per account |
| `billing.CreditReservation` | Estimated committed amount | CreditAccountId, BookingItemId, ReservedAmount, Currency, Status, ReleasedAtUtc? | One active reservation per item; convert to actual charge without double counting |
| `billing.Charge` | Immutable billable business event | BookingItemId, CustomerAccountId, ServiceContractId?, BillingProfileId, ChargeType, ServiceLocalDate, PurchaseOrderNumber?, NetAmount, TaxAmount, GrossAmount, Currency, SourceEventId, Status | Unique source event/charge type; one successful service charge per item; fee/reversal separate |
| `billing.Invoice` | Issued customer receivable | InvoiceNumber?, CustomerAccountId, BillingProfileId, ServiceContractId?, PurchaseOrderNumber?, BillingPeriodStart?, BillingPeriodEnd?, IssueDate?, DueDate?, Currency, NetTotal, TaxTotal, GrossTotal, BillingAddressSnapshot, Status | Unique invoice number when issued; totals derived from lines; issued documents immutable except settlement state |
| `billing.InvoiceLine` | Allocation of charge to invoice | InvoiceId, ChargeId, Description, Quantity, UnitPrice, NetAmount, TaxAmount, GrossAmount | Charge linked at most once to an active non-void invoice; amounts reconcile to charge |
| `billing.CreditNote` | Approved reduction to an issued invoice | InvoiceId, CreditNoteNumber, Reason, ApprovedByUserId, IssuedAtUtc, TotalAmount, Currency, Status | Unique number; no over-credit; do not erase original invoice |
| `billing.CreditNoteLine` | Adjustment detail | CreditNoteId, InvoiceLineId, NetAmount, TaxAmount, GrossAmount | Same invoice as parent; cumulative credit bounded by original line |
| `payment.Payment` | Receipt or provider attempt | CustomerAccountId, PaymentReference, Method, ProviderReference?, Amount, Currency, ReceivedAtUtc?, Status | Unique internal reference and provider transaction reference when present; no raw card number/CVV |
| `payment.PaymentAllocation` | Applied receipt | PaymentId, InvoiceId, Amount, AllocatedAtUtc, Status, ReversalOfId? (self-FK) | Matching account/currency; total net allocated ≤ settled amount; reversals immutable |
| `payment.Refund` | Return of funds | PaymentId, CreditNoteId?, RefundReference, Amount, Reason, ApprovedByUserId, Status, ProviderReference? | Unique reference; aggregate refund cannot exceed refundable amount; allocation reversed before refund if necessary |
| `payment.ReconciliationBatch` | Finance reconciliation run | PeriodStart, PeriodEnd, Provider?, Status, ReviewedByUserId?, ReviewedAtUtc? | Audit review and closure |
| `payment.ReconciliationEntry` | Match/mismatch evidence | ReconciliationBatchId, PaymentId?, RefundId?, ExternalReference, ExternalAmount, DifferenceAmount, Status, Resolution? | Unique external item within batch; unmatched rows may have neither FK |

Financial rules: `Gross = Net + Tax`; store line-level rounded results and sum them for the invoice. Outstanding = issued gross minus issued credit notes minus net settled allocations, floored at zero for receivable reporting; unapplied payments remain separate liabilities/credits. A refund does not itself reduce an invoice balance; its corresponding allocation reversal and any approved credit note determine that balance. Draft invoice charges remain unbilled for credit purposes until issue. No payment gateway calls inside a database transaction.

## 6.9 Identity, notification, audit and analytics domain

| Entity | Purpose | Key fields | Integrity / cardinality |
|---|---|---|---|
| `security.User` | Application identity reference | PersonId?, ExternalSubject, IdentityIssuer, Status | Unique issuer/subject; use identity provider for credentials |
| `security.Role` | Named permission group | RoleCode, Description | Unique code |
| `security.Permission` | Action capability | PermissionCode, Description | Unique code |
| `security.RolePermission` | Permission mapping | RoleId, PermissionId | Unique pair |
| `security.UserRoleScope` | Scoped grant | UserId, RoleId, ScopeType, CustomerAccountId?, StationId?, RegionId?, ValidFrom, ValidTo?, Status | Explicit scope type (account/station/region/global); valid scope combination; account grant requires active membership |
| `security.AuditEvent` | Security and governed decision evidence | ActorUserId?, Action, EntityType, EntityId, AccountId?, OccurredAtUtc, CorrelationId, Outcome, RedactedDetails? | Append-only; polymorphic EntityId is a reference, not a relational FK; restrict audit writers/readers |
| `integration.OutboxMessage` | Durable event delivery | EventId, EventType, SchemaVersion, AggregateId, Payload, OccurredAtUtc, Status, AttemptCount, NextAttemptUtc?, PublishedAtUtc? | Unique EventId; created in same transaction as domain change; AggregateId polymorphic |
| `integration.InboxMessage` | Idempotent consumption | ConsumerName, EventId, ProcessedAtUtc, Outcome | Unique consumer/event; business effect and inbox atomic |
| `integration.Notification` | Customer communication | EventId, BookingId?, InvoiceId?, RecipientPersonId, Channel, TemplateCode, DestinationSnapshot, Status | Unique event/recipient/channel/template; destinations restricted; customer preference applies |
| `integration.NotificationAttempt` | Delivery attempt | NotificationId, AttemptNumber, AttemptedAtUtc, ProviderMessageId?, Outcome, FailureCode? | Unique notification/attempt; no secrets in logs |
| `integration.CommunicationPreference` | Recipient channel choices | PersonId, Channel, Purpose, IsAllowed, ChangedAtUtc | Unique person/channel/purpose; distinguish transactional messages and marketing consent |
| `analytics.ProjectionCheckpoint` | Reporting freshness | ProjectionName, LastProcessedEventId?, LastRefreshedAtUtc, Status | Unique ProjectionName; operational freshness visible |
| `promotion.LoyaltyAccount` | Retail rewards (later) | CustomerAccountId, Status, PointsBalance | Unique account; nonnegative derived balance |
| `promotion.LoyaltyLedger` | Points changes (later) | LoyaltyAccountId, BookingItemId?, SourceOperationId, PointsDelta, Reason, OccurredAtUtc | Unique source operation; no duplicate rewards |
| `promotion.Promotion` | Effective-dated offer (later) | Code, ValidFrom, ValidTo, DiscountType, DiscountValue, EligibilityRule, Status | Unique code; approved rules; price snapshots |
| `promotion.PromotionRedemption` | Discount usage (later) | PromotionId, BookingItemId, DiscountAmount, Status | Unique promotion/item; limits enforced atomically |

Where tables reference `...ByUserId` or `...UserId`, the FK is `security.User`; `AccountId` in audit is optional customer account reference. Credit/financial exception approvals can be represented by an immutable audited approval record referenced by Handover, with finance role verification. If approvals become multi-step, introduce a dedicated Approval entity and workflow before enabling that capability. External IDs, correlation IDs and provider IDs are not relational FKs. Include business number generators, application-level enum constraints and idempotency operation identifiers in physical migrations.

## 6.10 Core entity relationship diagram

```mermaid
erDiagram
    CUSTOMER_ACCOUNT ||--o| ORGANIZATION : identifies
    CUSTOMER_ACCOUNT ||--o{ ACCOUNT_MEMBERSHIP : authorizes
    CUSTOMER_ACCOUNT ||--o{ ACCOUNT_VEHICLE : registers
    VEHICLE ||--o{ ACCOUNT_VEHICLE : associated_with
    CUSTOMER_ACCOUNT ||--o{ FLEET : owns
    FLEET o|--o{ ACCOUNT_VEHICLE : groups
    CUSTOMER_ACCOUNT ||--o{ SERVICE_CONTRACT : signs
    SERVICE_CONTRACT ||--o{ CONTRACT_SERVICE : prices
    SERVICE_CONTRACT ||--o{ ENTITLEMENT_POLICY : defines
    ENTITLEMENT_POLICY ||--o{ ENTITLEMENT_BUCKET : allocates
    CUSTOMER_ACCOUNT ||--o{ BOOKING : creates
    STATION ||--o{ BOOKING : hosts
    STATION ||--o{ BAY : contains
    BOOKING ||--|{ BOOKING_ITEM : contains
    VEHICLE ||--o{ BOOKING_ITEM : scheduled_for
    SERVICE_VERSION ||--o{ BOOKING_ITEM : specifies
    BOOKING_ITEM ||--o{ BAY_RESERVATION : reserves
    BAY ||--o{ BAY_RESERVATION : allocated_to
    BAY_RESERVATION ||--|{ BAY_RESERVATION_SLOT : blocks
    BOOKING_ITEM ||--o{ ENTITLEMENT_RESERVATION : claims
    ENTITLEMENT_BUCKET ||--o{ ENTITLEMENT_RESERVATION : tracks
    BOOKING_ITEM ||--o| CHECK_IN : arrives
    BOOKING_ITEM ||--o| WORK_ORDER : executes
    WORK_ORDER ||--o{ QUALITY_INSPECTION : inspected_by
    WORK_ORDER ||--o{ WORK_ASSIGNMENT : staffed_by
    BOOKING_ITEM ||--o{ CHARGE : generates
    INVOICE ||--o{ INVOICE_LINE : contains
    CHARGE ||--o{ INVOICE_LINE : billed_via
    PAYMENT ||--o{ PAYMENT_ALLOCATION : allocates
    INVOICE ||--o{ PAYMENT_ALLOCATION : receives
```

The diagram shows logical links, not every FK. Historical reservations/invoice lines are one-to-many; only one active association is allowed where the table constraints specify it. A confirmed booking has one or more items; an unsubmitted draft can temporarily have none.

## 6.11 Critical indexes and validations

| Data area | Required protection |
|---|---|
| Booking | Unique booking number; lookup by account/date/status and station/date/status; unique item/vehicle |
| Capacity | Active unique bay slot and vehicle slot indexes; reservation interval and actual occupancy lookup; closure and staffing interval checks |
| Contracts | Effective period nonoverlap checked under transaction locks; deterministic scope resolution; unique active entitlement reservation and bucket scope |
| Credit | Serialized credit account calculation; no duplicate active reservations or charge source events |
| Finance | Unique issued invoice number; charge/invoice linkage; unique payment/provider references; positive amounts and authorized adjustment limits |
| Security | Unique issuer/subject; scoped role lookup; explicit account ownership checks; audit correlation index |
| Integration | Unique outbox EventId and inbox ConsumerName/EventId; due-message index for retries |

Some cross-row invariants cannot be expressed as a simple SQL CHECK constraint. Enforce through domain transaction logic with database locking/constraints and integration tests. Foreign keys should normally restrict deletion of historical business records; use status transitions instead of cascading destructive deletes. Exact column widths, index includes, collation, migration strategy and performance tuning are physical-design follow-up work.

# 7. Lifecycle and state transitions

| Aggregate | Allowed normal progression | Alternate paths / restrictions |
|---|---|---|
| Customer account | Pending → Active → Suspended → Active | Closed terminal; outstanding balances remain collectible |
| Contract | Draft → PendingApproval → Approved → Active → Expired | Approved may become Active on effective date; Suspended/Terminated stop future eligibility; retain historical commitments; approved terms versioned |
| Booking header | Draft → Confirmed → InProgress → Closed | Rejected on validation (or rejected request audit); Cancelled if all items canceled; no-show-only booking closes with outcome NoShow; status derived from item states |
| Booking item | Draft → Confirmed → CheckedIn → InService → AwaitingInspection → Completed | Confirmed → Cancelled or NoShow; AwaitingInspection → Rework → AwaitingInspection; checked-in unsafe vehicle → Declined; manager-approved interrupted work → Aborted; terminal non-completed items do not consume service quota |
| Reservation | Active → Fulfilled | Active → Released or Replaced; keep slot history; actual occupancy separate |
| Entitlement reservation | Reserved → Consumed | Reserved → Released; reversals explicitly recorded when correcting errors |
| Credit reservation | Reserved → Converted | Reserved → Released; conversion atomic with charge |
| Work order | Created → Assigned → InProgress → AwaitingInspection → Completed | Failed inspection → Rework; Declined/Aborted where no successful service; release occupied bay safely |
| Invoice | Draft → Issued → PartiallyPaid → Paid | Draft → Void; issued corrections via credit note; fully credited invoice closed with credit outcome; overdue derived from due date and balance |
| Payment | Pending → Settled | Pending → Failed or Cancelled; settled amount unchanged; partial/full refund represented by Refund records and derived status |
| Refund | Requested → Approved → Processing → Settled | Rejected or Failed; provider reconciliation and retry without duplicate refund |
| Notification | Pending → Sending → Sent | RetryPending → Sending; permanently failed after retry policy; delivery receipt optional |

Booking header calculation: if all items cancelled then Cancelled; if all terminal then Closed (outcome Completed, PartialCompletion, NoShow, or NotServiced as appropriate); if any item checked in/started/completed and others not terminal then InProgress; otherwise Confirmed once submitted. Rescheduling is a recorded amendment, not a terminal state. No completion can be inferred just from elapsed scheduled time. Store header outcome as derived or transactionally maintained, and test its consistency with item states.

# 8. Development phases and detailed use cases

The 15 phases preserve the sequence in the earlier business overview. Each use case has a stable identifier, primary actor, preconditions/trigger, normal flow, exceptions and verifiable acceptance criteria. These are business-level specifications, not API endpoint designs. The initial local prototype may use seeded customers, stations, vehicles, catalog, staff coverage and a trusted development identity; minimal slot allocation and booking validation are mandatory from the first executable confirmation. Full master-data administration, policy automation and security hardening follow in their named phases. No externally accessible release may defer real authentication/authorization to Phase 8.

## Phase 1 — Basic vehicle booking

**Goal:** Deliver the smallest coherent booking workflow for one vehicle using seeded master data and an actual atomic bay allocation, rather than creating an invalid booking that later requires rewriting. **Data:** CustomerAccount, Vehicle, AccountVehicle, ServiceVersion, PriceVersion, Station, Bay, Booking, BookingItem, BayReservation, BayReservationSlot, BookingStatusHistory, RequestDeduplication.

### UC-01.01 — Create individual booking

- **Actor / trigger:** Individual customer or authorized receptionist requests a cleaning appointment.
- **Preconditions:** Active seeded account, eligible vehicle association, available service and station, known retail rate and valid time window.
- **Main flow:** Select vehicle, package, station and local date/window; validate; compute quote; allocate one compatible bay for contiguous service duration; commit booking, item and reservation; return booking number and assigned interval.
- **Alternatives:** Invalid vehicle/service, closed station, unavailable bay or duplicate overlapping appointment: reject with reason and alternative times where available; identical idempotency retry returns original result.
- **Acceptance:** One successful request produces one confirmed header/item and the correct number of active 15-minute slots; a conflicting request produces no confirmed records; no past dates or multi-vehicle retail requests (BR-02, BR-06, BR-07, BR-16).

### UC-01.02 — View booking and appointment details

- **Actor / trigger:** Customer requests booking number or history.
- **Preconditions:** Authorized account context and existing booking.
- **Main flow:** Retrieve booking summary, vehicle, service, location, assigned time, price and status; provide ordered history and item details.
- **Alternatives:** Unknown or out-of-scope booking returns non-disclosing not-found/denied response; canceled records remain visible to authorized users.
- **Acceptance:** Retrieval never changes capacity or status; customer cannot view another account; totals match item snapshots (BR-26).

### UC-01.03 — Cancel or reschedule appointment

- **Actor / trigger:** Customer or receptionist requests a change before service begins.
- **Preconditions:** Confirmed, unstarted item; self-service cutoff met or staff authorized.
- **Main flow:** Validate request; cancellation marks item and releases unused slots; reschedule finds alternative within same station/date, or creates a separately validated replacement booking for different station/date; persist status/change history. For same-date change, release old and reserve new atomically; different-date/station replacement requires an atomic transaction linking both bookings, with allowance and credit transferred/revalidated.
- **Alternatives:** Cutoff passed, service started, no suitable replacement or concurrent conflict; reject and retain existing appointment if rescheduling fails.
- **Acceptance:** Released capacity becomes bookable; failed reschedule leaves old reservation unchanged; repeated cancellation does not release twice (BR-19, BR-27).

## Phase 2 — Service catalog and service stations

**Goal:** Replace seeded-only setup with governed master-data management and searchable service offerings. **Data:** Service, ServiceVersion, ServiceTask, ServiceVehicleType, PriceVersion, Region, Station, Bay, StationService, StationVehicleType, OpeningHours.

### UC-02.01 — Manage service package and price versions

- **Actor / trigger:** Business administrator publishes a new or changed package.
- **Preconditions:** Authorized administrator, supported vehicle/bay types and valid effective dates.
- **Main flow:** Define name, tasks, duration, requirements, eligible vehicles and retail prices; validate 15-minute alignment; approve/publish effective version.
- **Alternatives:** Invalid duration, overlapping version or missing eligibility/price: reject publication; retire old versions rather than delete.
- **Acceptance:** New bookings use version effective on service date; confirmed bookings retain prior snapshots; invalid package cannot be booked (BR-14, CAP-04).

### UC-02.02 — Configure service station

- **Actor / trigger:** Head office or station administrator creates/updates a site.
- **Preconditions:** Active region and permitted configuration access.
- **Main flow:** Set code, address, timezone, hours, five default bay records, supported services/vehicles and basic staff coverage; activate only when valid.
- **Alternatives:** Duplicate station code, missing compatible bay or schedule conflict: reject; active reservations affected by later changes require resolution.
- **Acceptance:** Activated default site exposes four standard and one detailing bay; disabled site does not accept new bookings (CAP-01–CAP-05).

### UC-02.03 — Discover station services and availability

- **Actor / trigger:** Customer searches by station, date and package.
- **Preconditions:** Active catalog and station master records.
- **Main flow:** Filter station offerings by vehicle compatibility, return effective price, duration and feasible time windows from availability read model.
- **Alternatives:** No matching stations or time windows: return empty result with alternative criteria; preview may become stale.
- **Acceptance:** Detailing services are not offered at stations without eligible bays; closed times omitted; availability preview never creates reservations (CAP-07).

## Phase 3 — Corporate account management

**Goal:** Establish organizations and authorized membership independent of retail users; also add individual self-registration. **Data:** CustomerAccount, Organization, Person, BillingProfile, AccountMembership, FleetMemberScope, security scope references.

### UC-03.01 — Register and activate corporate account

- **Actor / trigger:** Sales/account officer receives corporate onboarding request.
- **Preconditions:** Legal organization details, contact and billing profile supplied.
- **Main flow:** Create pending account and organization, check duplicate registration, create billing profile, verify information, approve and activate account.
- **Alternatives:** Duplicate legal entity or missing documentation: flag review; rejected/suspended account cannot book.
- **Acceptance:** Unique account number; one organization per corporate account; activation alone does not imply approved service contract (BR-05).

### UC-03.02 — Manage corporate users and account status

- **Actor / trigger:** Corporate administrator or Alpha account officer adds, removes or suspends an authorized member.
- **Preconditions:** Account exists; actor has appropriate account authority.
- **Main flow:** Invite/associate person, assign membership and role scope, optionally restrict fleets; revoke access on suspension and record audit event.
- **Alternatives:** Cross-account membership modification or privilege escalation denied; pending membership grants no booking access.
- **Acceptance:** Active permitted member can act for own account only; revoked membership cannot create new bookings; existing service obligations remain visible to authorized staff (BR-26).

### UC-03.03 — Register individual customer

- **Actor / trigger:** Individual customer or authorized receptionist creates a retail account.
- **Preconditions:** Verified contact or approved staff onboarding.
- **Main flow:** Create Person and individual CustomerAccount with primary person, billing profile and appropriate identity/membership link; activate after verification; proceed to UC-04.01.
- **Alternatives:** Duplicate contact or identity requires account recovery or staff review, not automatic account merge.
- **Acceptance:** Unique account number, no organization row, only authorized customer can manage account; inactive account cannot book. Phase 1 uses seeded records; public self-registration requires production identity controls.

## Phase 4 — Fleet and vehicle management

**Goal:** Maintain authoritative account-vehicle relationships and vehicle eligibility. **Data:** Vehicle, VehicleType, Fleet, AccountVehicle, FleetMemberScope.

### UC-04.01 — Register individual or corporate vehicle

- **Actor / trigger:** Customer, fleet manager or authorized station staff adds a vehicle.
- **Preconditions:** Active account; valid vehicle identity and permitted relationship.
- **Main flow:** Normalize registration/jurisdiction, check existing physical vehicle, create or associate vehicle, assign optional fleet, record effective date and status.
- **Alternatives:** Duplicate active association, incompatible vehicle category or ambiguous registration: reject or escalate; never silently transfer ownership.
- **Acceptance:** Same registration/jurisdiction maps to one active physical identity; account eligibility remains explicit; foreign-account association is not exposed (BR-05, BR-07).

### UC-04.02 — Maintain fleet and vehicle eligibility

- **Actor / trigger:** Fleet manager groups, transfers, deactivates or imports vehicles.
- **Preconditions:** Account and actor permitted; bulk rows validated.
- **Main flow:** Create fleet; assign eligible account vehicles; validate changes; review future booking impact on deactivation; apply effective-dated changes and record outcome per import row.
- **Alternatives:** Invalid rows return actionable errors; cross-account fleet assignment rejected; deactivation with upcoming bookings triggers review.
- **Acceptance:** Fleet membership is scoped; vehicle cannot be booked after effective deactivation; historical completed services remain associated with the original account.

## Phase 5 — Corporate fleet booking

**Goal:** Introduce the primary enterprise booking scenario. Initially use approved seeded contract/rate/allowance/credit records until Phase 10 provides full contract administration. **Data:** Booking, BookingItem, AccountVehicle, ServiceContract, ContractService, entitlement and credit reservation entities, bay reservations.

### UC-05.01 — Submit bulk corporate fleet booking

- **Actor / trigger:** Authorized fleet manager requests service for multiple registered vehicles.
- **Preconditions:** Active account, membership, effective seeded approved agreement, eligible registered vehicles, station and window.
- **Main flow:** Select 1–50 distinct vehicles, service per vehicle, station/date/window and required PO; compute item-level quote; validate all items and contract policies; allocate all capacity, quota and credit; commit one booking header and N items; return timetable.
- **Alternatives:** 51 vehicles, duplicate IDs, expired agreement, insufficient allowance/credit or unavailable slot: reject entire request; return per-item errors without unauthorized data.
- **Acceptance:** Fifty valid 30-minute services fit 09:00–14:00 at fully available default station; fifty-one rejected before allocation; any failed item leaves zero committed reservations (BR-01, BR-03, BR-04, BR-28).

### UC-05.02 — View and amend corporate fleet booking

- **Actor / trigger:** Fleet manager reviews schedule or requests item cancellation/reschedule.
- **Preconditions:** Scoped account and confirmed unstarted affected items.
- **Main flow:** Show vehicle timetable and aggregate status; select affected items; apply cancellation or atomic rescheduling; update totals, entitlements, credit and history; provide revised itinerary.
- **Alternatives:** Started item or unauthorized vehicle scope denied; other confirmed items remain unchanged; failed amendment preserves old schedule.
- **Acceptance:** Cancel one vehicle out of 20 and retain 19 appointments; release only its entitlement, credit and capacity; report revised aggregate state (BR-19, BR-27).

## Phase 6 — Booking limits and business validations

**Goal:** Complete policy engine, deterministic entitlement/credit enforcement, revalidation and explainable rejection. **Data:** EntitlementPolicy, EntitlementBucket, EntitlementReservation, EntitlementLedger, CreditAccount, CreditReservation, RequestDeduplication, AuditEvent.

### UC-06.01 — Validate account, agreement and service eligibility

- **Actor / trigger:** Booking workflow evaluates a proposed service.
- **Preconditions:** Request identifies account, actor, date, vehicles, station and services.
- **Main flow:** Validate actor scope, account status, membership, ownership, vehicle/contract dates, station/service compatibility, price and PO requirements; return stable reason codes and permitted alternatives.
- **Alternatives:** Multiple possible contract rates are configuration error; expired/suspended membership or agreement rejects; unexpected validation failure is not treated as eligibility success.
- **Acceptance:** Ineligible vehicle cannot receive a confirmed booking even if capacity is free; rejection reason differentiates account, vehicle, contract and service errors (BR-05, BR-13, BR-14).

### UC-06.02 — Reserve, consume and release entitlement

- **Actor / trigger:** Booking confirmation, completion or cancellation changes quota.
- **Preconditions:** Effective policy and matching period bucket; account/vehicle eligible.
- **Main flow:** Lock bucket; calculate reserved + consumed; reserve available units; consume once on completion; release unused reservation on cancellation/no-show; move across periods only in atomic replacement.
- **Alternatives:** Allowance exceeded or concurrent reservation wins: reject; duplicate completion event is idempotent; correction requires approved ledger reversal.
- **Acceptance:** Four monthly washes allowed, fifth rejected while four reserved/consumed; cancel one and one unit becomes available; simultaneous requests cannot exceed quota (BR-08, BR-09).

### UC-06.03 — Enforce corporate credit and idempotency

- **Actor / trigger:** Fleet booking confirmation requests credit reservation.
- **Preconditions:** Active credit account and valid quote.
- **Main flow:** Lock credit account, compute current exposure without duplication, compare with limit, reserve amount and persist request key with result; convert to charge on delivery.
- **Alternatives:** Insufficient credit, suspended account, key reused with changed payload or concurrent conflict: reject without partial effects.
- **Acceptance:** PKR 490,000 exposure plus PKR 20,000 quote fails default 500,000 limit; repeated same successful request creates no extra booking or exposure (BR-10, BR-16).

## Phase 7 — Station capacity and reservations

**Goal:** Extend minimal allocation into staffed, maintenance-aware, concurrency-tested station scheduling and operational recovery. **Data:** Bay, OpeningHours, Closure, BayStaffingBlock, CapacityImpact, BayReservation, BayReservationSlot, ActualBayOccupancy.

### UC-07.01 — Publish capacity calendar

- **Actor / trigger:** Station manager sets upcoming operating hours, bay and technician availability.
- **Preconditions:** Active station, configured bays and qualified staff.
- **Main flow:** Publish staffed blocks, configure closure/maintenance, compute affected reservations, resolve conflicts before planned change; emergency closure produces impact list and alerts.
- **Alternatives:** Technician assigned to two bays simultaneously, unqualified staff or conflicting closure: reject/require authorized resolution.
- **Acceptance:** Default five fully staffed bays permit five simultaneous compatible cars; if two staff positions unavailable, effective capacity reduces to three (CAP-01, CAP-05, CAP-09).

### UC-07.02 — Allocate and release capacity safely

- **Actor / trigger:** Booking or amendment requests contiguous bay allocation.
- **Preconditions:** Valid compatible service duration and scheduling window.
- **Main flow:** Determine feasible complete batch; acquire locks; recheck availability; reserve each block; commit with booking, entitlement and credit; release unused blocks on approved cancellation.
- **Alternatives:** Race, no compatible interval or search bound reached: retry safely or return explicit conflict/unresolved result; do not silently accept partial batch.
- **Acceptance:** Six concurrent one-car requests for same exclusive 30-minute window across five free bays result in at most five confirmed items; no duplicate bay/vehicle slot; failed batch rolls back completely (BR-04, CAP-04, CAP-06).

### UC-07.03 — Handle operational disruption and overruns

- **Actor / trigger:** Manager receives maintenance outage, staffing loss or service overrun.
- **Preconditions:** Impacted current or future reservations identified.
- **Main flow:** Mark unavailable bay/time; identify affected customers; safely reassign or reschedule with consent; record decision and update timetable; communicate delay; never allocate actual occupied bay to another car.
- **Alternatives:** No replacement capacity: offer later appointment or cancel according to policy; preserve actual occupancy history.
- **Acceptance:** A car still in bay at scheduled end prevents next actual start there; original reservations cannot be silently displaced (CAP-08–CAP-10).

## Phase 8 — Authentication and authorization

**Goal:** Formalize enterprise identity, RBAC, scoped resource checks and audit. Production-grade authentication is a prerequisite for external access, not a permission to expose Phases 1–7 anonymously. **Data:** User, Role, Permission, RolePermission, UserRoleScope, AccountMembership, AuditEvent.

### UC-08.01 — Authenticate customer or staff identity

- **Actor / trigger:** User signs in through approved identity provider.
- **Preconditions:** Valid identity provider registration, active application user/membership where required.
- **Main flow:** Verify token signature, issuer, audience and expiry; associate external subject to application identity; obtain active roles/scopes; establish authorized request context.
- **Alternatives:** Invalid/expired token returns authentication failure; valid token without active permission returns authorization failure; secrets never logged.
- **Acceptance:** Anonymous protected request fails; expired credentials cannot access bookings; provider subject cannot be confused across issuers.

### UC-08.02 — Authorize resource action and manage role grants

- **Actor / trigger:** User accesses booking, fleet, station or finance resource; authorized admin changes grants.
- **Preconditions:** Authenticated active identity; role and matching scope required.
- **Main flow:** Evaluate permission plus resource ownership; grant/revoke scoped role using authorized process; record sensitive action and denial audit as appropriate.
- **Alternatives:** Role without matching scope denied; self-elevation rejected; revocation invalidates future authorized requests using current membership checks.
- **Acceptance:** Fleet manager of account A cannot read account B even with known booking ID; technician cannot issue invoice; manager cannot override physical capacity (BR-17, BR-26).

## Phase 9 — Vehicle check-in and service execution

**Goal:** Convert a booking into verifiable physical work and a billable completion event. **Data:** CheckIn, ConditionAttachment, WorkOrder, WorkAssignment, ActualBayOccupancy, WorkTask, QualityInspection, Handover, BookingItem, Charge.

### UC-09.01 — Check in a scheduled vehicle or walk-in

- **Actor / trigger:** Receptionist receives vehicle at station.
- **Preconditions:** Confirmed eligible appointment within grace window; walk-in first creates valid booking through same allocator.
- **Main flow:** Verify vehicle/account/appointment, revalidate eligibility, document pre-existing condition and safety concerns, record arrival, create work order and update status.
- **Alternatives:** Late arrival, inactive eligibility or unsafe vehicle: reschedule, decline or escalate; no walk-in bypass of capacity.
- **Acceptance:** Duplicate check-in does not create duplicate work order; out-of-grace arrival requires approved handling; unsafe declined item releases unused reservations (BR-21, BR-29).

### UC-09.02 — Assign and perform work

- **Actor / trigger:** Station manager assigns job; technician starts service.
- **Preconditions:** Checked-in vehicle, safe free compatible bay, available qualified technician.
- **Main flow:** Assign staff; verify actual occupancy; start work; record checklist, notes and timing; mark mandatory tasks done; submit for inspection.
- **Alternatives:** Bay occupied, staff absent, unsafe condition or failure: block start or escalate; aborted work records reason and safe release.
- **Acceptance:** No concurrent actual occupancy of same bay or overlapping technician execution; no work starts without check-in and assignment (BR-22).

### UC-09.03 — Inspect, complete and release vehicle

- **Actor / trigger:** Independent quality inspector reviews completed work; receptionist handles handover.
- **Preconditions:** Required tasks completed; inspector authorized and independent of executing technician.
- **Main flow:** Record inspection; if pass, complete work and booking item, release occupancy, consume entitlement, convert credit to charge, persist completion event; hand over when retail payment confirmed or finance exception approved; corporate terms allow credit handover.
- **Alternatives:** Failed inspection triggers rework then repeat inspection; no double charge; payment failure prevents ordinary retail handover but not factual service completion.
- **Acceptance:** Failed inspection cannot generate successful completion charge; repeated completion event produces one charge; handover is auditable (BR-11, BR-23, BR-24).

### UC-09.04 — Mark no-show or decline service

- **Actor / trigger:** Receptionist or scheduled process identifies unarrived vehicle after grace; manager declines unsafe vehicle.
- **Preconditions:** No successful service delivery; applicable status and reason verified.
- **Main flow:** Record no-show/declined reason, close item, release unused capacity/quota/credit, post contractual fee only if enabled, notify customer.
- **Alternatives:** Vehicle already checked in or started: use decline/abort workflow, not no-show; duplicate closure ignored safely.
- **Acceptance:** No wash quota consumed for no-show; fee default zero; later booking can use released slots (BR-20, BR-21).

## Phase 10 — Pricing and corporate contracts

**Goal:** Replace seeded commercial policies with approved, versioned agreement administration and transparent pricing. **Data:** ServiceContract, ContractService, ContractStation, EntitlementPolicy, PriceVersion, BillingProfile, CreditAccount, booking snapshots.

### UC-10.01 — Create, approve and renew corporate agreement

- **Actor / trigger:** Account officer prepares negotiated contract; authorized manager/finance approves.
- **Preconditions:** Active corporate account, documented rates, service and station scope, quota, dates, payment terms and credit configuration.
- **Main flow:** Draft agreement with terms; validate effective periods and scope; submit; independent approval; activate on effective date; renewal creates new version/agreement and explicit approval.
- **Alternatives:** Overlapping ambiguous contract, missing rate, invalid quota or insufficient approval: reject; suspension/termination triggers affected booking review.
- **Acceptance:** Draft cannot authorize booking; expired agreement cannot authorize new service outside validity; historical price remains unchanged (BR-05, BR-13, BR-30).

### UC-10.02 — Calculate and snapshot price

- **Actor / trigger:** Customer requests quote or booking amendment.
- **Preconditions:** Eligible service/vehicle/date and valid price source.
- **Main flow:** Select contract or retail rate deterministically; calculate net, configured tax and gross per item; sum quote; capture price/version and duration snapshots on confirmation.
- **Alternatives:** Missing/ambiguous rate, unsupported currency or invalid tax configuration: reject; approved changes require requote and credit check.
- **Acceptance:** Corporate rate overrides retail without stacking promotions; catalog price change after confirmation does not change quoted total (BR-14, BR-15, BR-27).

## Phase 11 — Billing and invoicing

**Goal:** Generate accurate, auditable invoices from actual completed service or authorized fee charges. **Data:** Charge, Invoice, InvoiceLine, CreditNote, CreditNoteLine, CreditReservation.

### UC-11.01 — Post charge and issue retail invoice

- **Actor / trigger:** Successful work completion or authorized fee event.
- **Preconditions:** Valid immutable price snapshot and billable event; no previous charge with same source.
- **Main flow:** Post charge once; generate retail draft invoice, validate totals and issue number/date; set payment due; expose invoice to customer and finance.
- **Alternatives:** Duplicate event ignored; missing snapshot/error creates exception queue; no invoice from uncompleted ordinary booking.
- **Acceptance:** Invoice line matches charge and tax rounding; retry does not produce duplicate invoice charge; payment status independent of completion (BR-11, BR-24).

### UC-11.02 — Generate consolidated corporate invoice

- **Actor / trigger:** Finance officer or scheduled monthly billing process.
- **Preconditions:** Approved billing profile, period closed, uninvoiced posted charges and applicable terms.
- **Main flow:** Select prior-month charges, group by account/profile/currency and required contract/PO, create draft, validate totals, issue once, compute due date, send statement/notification.
- **Alternatives:** Missing PO or billing details flags exception; rerun excludes already issued charges; late postings included in subsequent cycle.
- **Acceptance:** Twenty completed PKR 800 services (zero sample tax) total PKR 16,000; canceled uncharged appointments excluded; issued invoice cannot be silently rewritten (BR-12, BR-24).

### UC-11.03 — Correct invoice through credit note

- **Actor / trigger:** Accounts officer identifies erroneous billed service; finance approves adjustment.
- **Preconditions:** Issued invoice with eligible remaining creditable amount.
- **Main flow:** Record reason, identify lines and amounts, approve credit note, issue unique number, update receivable and credit exposure; coordinate refund if overpaid.
- **Alternatives:** Over-credit, unauthorized approval or duplicate request denied; draft invoice can be voided before issue rather than credited.
- **Acceptance:** Original invoice and lines remain intact; outstanding balance decreases only by approved credit; audit trail identifies approver (BR-24).

## Phase 12 — Payments

**Goal:** Collect, allocate, refund and reconcile customer payments without corrupting receivables. **Data:** Payment, PaymentAllocation, Refund, ReconciliationBatch, ReconciliationEntry.

### UC-12.01 — Record and allocate payment

- **Actor / trigger:** Customer pays online or accounts/reception records verified receipt.
- **Preconditions:** Customer account and currency known; amount positive; payment method allowed.
- **Main flow:** Create pending payment, verify settlement/provider callback or approved manual receipt, mark settled, allocate amount across eligible invoices, update settlement and exposure.
- **Alternatives:** Failed/duplicate callback, unknown invoice, overpayment or currency mismatch: do not mark unverified receipt settled; hold unallocated amount as customer credit.
- **Acceptance:** Partial payment leaves correct outstanding balance; duplicate callback does not duplicate receipt/allocation; no raw card credentials stored.

### UC-12.02 — Approve and process refund

- **Actor / trigger:** Customer requests eligible refund or finance identifies overpayment.
- **Preconditions:** Settled payment, refundable balance, valid reason and independent approval.
- **Main flow:** Validate amount; record refund request; approve; reverse relevant payment allocation where necessary; call provider with idempotency reference; verify settlement and reconcile accounting.
- **Alternatives:** Provider failure remains pending/failed for investigation; excess refund rejected; retry with same provider reference cannot double-pay.
- **Acceptance:** Aggregate settled refunds never exceed refundable receipt; invoice remains correct after allocation reversal and any credit note; original payment retained (BR-24).

### UC-12.03 — Reconcile payments and refunds

- **Actor / trigger:** Finance receives daily bank/provider settlement file or feed.
- **Preconditions:** Approved source data and reconciliation period.
- **Main flow:** Import unique external references; match receipts/refunds and amounts; report discrepancies; investigate and resolve with audited adjustments; close reconciliation batch.
- **Alternatives:** Unknown, duplicate or mismatched settlement flagged; unresolved entries prevent normal closure unless exception approval exists.
- **Acceptance:** Matched amounts reconcile; repeat import does not duplicate reconciliation records; discrepancy report is traceable to external reference.

## Phase 13 — Notifications

**Goal:** Reliable asynchronous communication for customer and operational events. **Data:** OutboxMessage, InboxMessage, Notification, NotificationAttempt, CommunicationPreference.

### UC-13.01 — Send booking and invoice communication

- **Actor / trigger:** Confirmed, amended, canceled, completed booking or issued invoice event.
- **Preconditions:** Domain event durably committed, permitted destination and template.
- **Main flow:** Publish outbox message; idempotent consumer creates notification; render appropriate data; send via configured channel; persist result/provider reference.
- **Alternatives:** Provider unavailable: retry independently; invalid destination permanently fails and alerts operations if material; no rollback of confirmed booking.
- **Acceptance:** Booking confirmation succeeds even when email/SMS unavailable; redelivery creates at most one logical notification per event/recipient/channel/template (BR-25).

### UC-13.02 — Send reminders and manage delivery failures

- **Actor / trigger:** Scheduler identifies upcoming appointments; operations reviews failed deliveries.
- **Preconditions:** Active confirmed item, current appointment time, allowed channel.
- **Main flow:** Schedule reminder 24 hours before service (if booked earlier) and two hours before start; aggregate corporate reminders by booking and upcoming appointments when practical; skip obsolete schedule revisions; retry transient failure at 1, 5, 15, 60 minutes after successive failures, then mark failed; permit audited manual retry.
- **Alternatives:** Canceled/rescheduled appointment invalidates old reminder; opted-out marketing messages not sent; essential transactional communications follow approved policy.
- **Acceptance:** No reminder for canceled item; rescheduled item gets correct new time; retry limit enforced; no duplicate business notification on event replay.

## Phase 14 — Reporting and analytics

**Goal:** Provide actionable operational and financial visibility without modifying authoritative transactional records. **Data:** read-only views/projections over booking, station, ops, billing and payment; ProjectionCheckpoint.

### UC-14.01 — View station and regional operational dashboard

- **Actor / trigger:** Station/region manager selects date range and site scope.
- **Preconditions:** Authorized reporting scope; source data available.
- **Main flow:** Calculate scheduled/completed vehicles, booked utilization, actual occupancy, no-shows, on-time starts, inspections and service mix; show refresh timestamp and drill-down.
- **Alternatives:** Stale/incomplete projection flagged, not displayed as zero; unauthorized station excluded.
- **Acceptance:** Five occupied bays during a fully staffed 30-minute block yield 100% scheduled utilization for that block; canceled reservations excluded from active future utilization; scope respected.

### UC-14.02 — View finance and corporate utilization reports

- **Actor / trigger:** Finance manager or corporate administrator reviews account/period.
- **Preconditions:** Reporting permission and relevant account scope.
- **Main flow:** Aggregate completed service charges, issued invoices, receipts, outstanding/overdue balances, entitlement reserved/consumed/remaining and contract usage; reconcile drill-down to source rows.
- **Alternatives:** Different business dates (service, invoice, receipt) clearly labeled; missing data flagged; corporate users only view own account.
- **Acceptance:** Totals match source ledgers, credit notes and allocations; income measures are not incorrectly equated to cash collected; no cross-account access.

## Phase 15 — Advanced business capabilities

**Goal:** Extend established core workflow without destabilizing booking and financial invariants. These are selected proposed advanced features, not required for the initial release. **Data:** LoyaltyAccount, LoyaltyLedger, Promotion, PromotionRedemption, plus future governed feature tables if approved.

### UC-15.01 — Award and redeem retail loyalty points

- **Actor / trigger:** Retail customer completes eligible paid service or redeems reward on next booking.
- **Preconditions:** Active loyalty membership, approved effective reward policy, sufficient balance.
- **Main flow:** Award points once after qualifying paid service; reserve/redemption at quote confirmation; apply approved discount; commit ledger; reverse points for qualifying cancellation/refund under approved policy.
- **Alternatives:** Duplicate event, insufficient points or ineligible corporate booking denied; no negative balance.
- **Acceptance:** Duplicate paid-service event awards once; canceled redemption restores unused points exactly once; price snapshot and financial totals reconcile.
- **Proposed default:** 1 point per PKR 100 of eligible net retail spend; 1 point = PKR 1 redemption value, max 20% of eligible service net price, no expiry initially. Corporate contracts excluded unless explicitly approved.

### UC-15.02 — Configure and apply promotional offers

- **Actor / trigger:** Marketing administrator publishes offer; retail customer requests quote.
- **Preconditions:** Approved date range, service eligibility, redemption rules and discount limits.
- **Main flow:** Publish promotion; validate eligibility and usage; apply best single permitted discount with no stacking by default; reserve redemption on confirmation; consume/release as appropriate.
- **Alternatives:** Expired offer, exhausted limit, ineligible account or conflicting reward: reject discount without corrupting original quote.
- **Acceptance:** Discount never exceeds eligible net charge; concurrent last redemption cannot be used twice; prior confirmed prices remain unchanged.

### UC-15.03 — Suggest alternative capacity and forecast demand

- **Actor / trigger:** Customer receives unavailable window; station manager plans future staffing.
- **Preconditions:** Sufficient authorized booking/operations history; current station capability and capacity data.
- **Main flow:** Offer nearby permitted stations/dates using live availability preview; forecast demand from historical data; manager reviews staffing recommendations; any reservation follows normal confirmation transaction.
- **Alternatives:** Sparse history or uncertain forecast: identify limitations; do not auto-change capacity, price or booking without authorization.
- **Acceptance:** Suggested availability is not represented as confirmed; recommendation respects account/contract constraints; manual override cannot violate CAP-01/BR-17.
- **Deferred design:** Forecast model, data retention, waitlist, subscriptions, multi-day bulk scheduling and mobile operations require additional requirements and data-model extensions before implementation.

# 9. Security, reporting and non-functional requirements

## 9.1 Security and governance

| Requirement | Baseline control |
|---|---|
| Access isolation | Authenticate all external protected requests; role + account/station/region scope; service-to-service identity when distributed. |
| Sensitive data | Minimize contact, registration and condition data; encrypt transport and storage; restrict attachment access; never store full card number or CVV. |
| Separation of duties | Independent commercial approval, finance adjustments/refunds and quality inspection; audit exception approvals. |
| Audit | Record actor, time, correlation, action, entity and reason for material changes; redact PII from general application logs. |
| Retention | Proposed operational log retention 90 days, intake photos 90 days unless dispute/hold, business/audit/financial records 7 years as a planning assumption only; legal and privacy review required before production. |
| Availability and recovery | Proposed targets: 99.9% monthly API availability, RPO 15 min, RTO 4 hours; verify using deployment and restore tests. |
| Performance | Proposed target: p95 under 500 ms for ordinary reads; under 2 s for single-item confirmation; bulk 50-item request target under 5 s under agreed load, with safe timeout/retry. Validate through performance tests; not a measured guarantee. |
| Consistency | Atomic confirmation and financial state changes in shared database; transactional outbox and idempotent consumers for asynchronous side effects. |
| Observability | Structured logs, trace/correlation ID, booking/charge/invoice IDs, allocation conflict counts, event lag, delivery failure, health checks; avoid sensitive payload logging. |
| Accessibility | Keyboard-operable customer/station workflows, readable validation errors, accessible reports. |

## 9.2 KPI definitions

| KPI | Definition |
|---|---|
| Scheduled utilization | Reserved staffed bay-blocks / available staffed bay-blocks for selected period; use preserved booking history for historical snapshots, not merely current active slots. |
| Actual utilization | Actual occupied bay-minutes / staffed open bay-minutes for period; clip intervals at reporting bounds and flag out-of-hours work. |
| Completed vehicles | Count of completed BookingItems by service completion local date; count distinct vehicles separately if required. |
| No-show rate | No-show items / (confirmed appointment items due in period excluding prior cancellations); zero denominator shown N/A. |
| On-time start rate | Items started no later than 15 minutes after scheduled start / started items in period; early safe starts counted on time. |
| First-pass quality | Work orders passing first inspection / work orders with first inspection in period. |
| Rework rate | Work orders needing rework / work orders inspected in period. |
| Billed net revenue measure | Issued invoice net amount less issued credit note net amounts; accounting revenue recognition requires finance policy. |
| Collections | Settled receipts less settled refunds, by settlement date. |
| Outstanding receivables | Issued invoice gross minus issued credit notes and net settled allocations; overdue subset has positive outstanding and due date before report date. |
| Entitlement remaining | Allowed units minus reserved and consumed (unlimited displayed explicitly). |

# 10. End-to-end example and acceptance scenarios

## 10.1 Worked example — Metro Logistics

Illustrative corporate account: Metro Logistics has 500 registered eligible vehicles, one 12-month approved agreement, four standard fleet washes per vehicle/calendar month, PKR 800 net per wash, PKR 500,000 credit limit and 30-day payment terms. Assume all 20 selected vehicles have unused monthly allowance, required permissions and no conflicting appointment; all five bays are staffed and free.

1. Fleet manager requests 20 distinct vehicles at Station 01 on a single date, 09:00–11:00, Fleet Standard Wash (30 minutes).
2. System validates account, membership, contract, vehicle eligibility, service, quota and credit. Quote: 20 × PKR 800 = PKR 16,000 (sample tax zero).
3. Allocator creates four waves of five cars, 09:00, 09:30, 10:00 and 10:30. Confirms one Booking, 20 BookingItems, 20 BayReservations, 40 BayReservationSlots, 20 entitlement reservations and 20 credit reservations, in one transaction. Outbox event queued.
4. Vehicles arrive in waves; receptionist checks in; qualified technicians execute work; independent inspectors approve each completed service. Two vehicles are canceled before cutoff: their quota and credit reservations are released, and unused slots made available. No fee under default policy.
5. Eighteen successful services generate 18 charges × PKR 800 = PKR 14,400. Eighteen units consumed across respective vehicle buckets, two released. Credit reservation conversion avoids double counting.
6. Finance issues consolidated monthly invoice of PKR 14,400 if these are the only eligible uninvoiced charges. Customer pays PKR 10,000, leaving PKR 4,400 outstanding. Later settlement of PKR 4,400 closes invoice. Reconciliation verifies both receipts.
7. Dashboard reports 18 completed, 2 canceled, 0 no-show from this booking, service and financial totals with the appropriate dates.

## 10.2 Acceptance test matrix

| Test ID | Given / when | Expected result | Rules / use cases |
|---|---|---|---|
| AT-01 | 50 eligible vehicles, five free staffed bays, 30-min service and 5-hour window | 50 items in 10 waves; one confirmed booking | BR-01, CAP-01, UC-05.01 |
| AT-02 | 51 requested vehicles | Rejected before reservation | BR-01, UC-05.01 |
| AT-03 | Duplicate vehicle within corporate batch | Whole request rejected | BR-01 |
| AT-04 | Six simultaneous one-car requests restricted to one 30-min window, five free bays | At most five confirmed, no overlap | CAP-01, UC-07.02 |
| AT-05 | Five physical bays, three staffed and compatible | At most three simultaneous scheduled cars | CAP-05, UC-07.01 |
| AT-06 | Two detailing-only requests for identical 3-hour window, one detailing bay | At most one confirmed separately; two-item atomic batch rejected | CAP-02, BR-04 |
| AT-07 | One item in 20-car batch ineligible | No confirmed items, slots, credit or quota reservations | BR-04, BR-05 |
| AT-08 | Same vehicle requested at overlapping times in two stations | At most one confirmation | BR-07 |
| AT-09 | Four units reserved/consumed this month; fifth requested | Fifth rejected; unstarted cancellation restores one unit | BR-08, BR-09 |
| AT-10 | Exposure 490,000 + quote 20,000, limit 500,000 | Rejected with credit reason | BR-10 |
| AT-11 | Account manager requests unrelated account booking | Denied without resource disclosure | BR-26, UC-08.02 |
| AT-12 | Same idempotency key + same payload retried | Original booking returned; no duplicate side effects | BR-16 |
| AT-13 | Same key + different payload | Conflict, original booking unchanged | BR-16 |
| AT-14 | Cancellation exactly 2 hours before start | Self-service cancellation succeeds, free | BR-19 |
| AT-15 | Reschedule cannot find feasible replacement | Existing slot and entitlement remain reserved | BR-19, UC-05.02 |
| AT-16 | No arrival after 15-minute grace and check | No-show closure; unused quota released, default no fee | BR-20, BR-21 |
| AT-17 | Previous car remains physically in bay at next start | Next actual start blocked/reassigned safely | CAP-08 |
| AT-18 | Failed quality inspection | Rework required; no successful completion charge | BR-23 |
| AT-19 | Completion event delivered twice | One charge, one entitlement consumption | UC-09.03, UC-11.01 |
| AT-20 | Confirmed price 800, later rate becomes 900 | Existing item stays 800 unless approved amendment | BR-14, BR-27 |
| AT-21 | 18 completed, 2 canceled, 800 per wash | Invoice 14,400 before any applicable configured taxes | UC-11.02 |
| AT-22 | Invoice 14,400; settled allocation 10,000 | Outstanding 4,400; partial payment | UC-12.01 |
| AT-23 | Duplicate provider payment callback | No duplicate settled receipt or allocation | UC-12.01 |
| AT-24 | Notification provider failure after booking commit | Booking remains confirmed; retry tracked | BR-25 |
| AT-25 | Approved closure affects future confirmed booking | Impact identified, reviewed and resolved; no silent displacement | CAP-09 |
| AT-26 | Contract expired on service date (exclusive end) | Booking rejected even if request made earlier | BR-13 |
| AT-27 | Month-crossing replacement appointment | New booking/reservation and old cancellation coordinated atomically; quota in correct month | BR-09, UC-01.03 |
| AT-28 | Issued invoice correction | Original retained; approved credit note reduces balance | BR-24, UC-11.03 |
| AT-29 | Walk-in arrives when all five bays allocated | Offer next feasible time; no capacity bypass | BR-17, UC-09.01 |
| AT-30 | Later price change or item cancellation | Historical snapshot and change record retained; only authorized financial adjustments | BR-24, BR-27 |

# 11. Implementation boundaries and release roadmap

## 11.1 Proposed initial service boundaries

| Service/module | Owned business capabilities | Initial schemas |
|---|---|---|
| Booking Service | Request, appointment, validation orchestration, scheduled reservation | booking |
| Corporate Account Service | Customer/organization, memberships, agreement and entitlement | customer (except fleet ownership below), contract |
| Fleet Service | Vehicle identity, fleet and account-vehicle eligibility | customer vehicle/fleet tables; later separate schema if needed |
| Station Operations Service | Station, catalog initially, staffing, execution, inspection | station, catalog, ops |
| Billing Service | Credit exposure, charges, invoices and adjustments | billing |
| Payment Service | Receipts, allocation and refund/reconciliation | payment |
| Notification Service | Communication and retry | integration notification tables |
| Identity / reporting components | Identity integration, authorization, audit; reporting read models | security, analytics |

This is a proposed ownership map aligned with the handbook's Booking, Corporate Account, Fleet, Station Operations, Billing, Payment and Notification services. Do not deploy every service on day one. Catalog can be extracted when its ownership/lifecycle warrants it. Each producer owns its outbox and each consumer its inbox logically, even when initially sharing integration tables.

## 11.2 Release checkpoints and dependencies

| Phase | Deliverable / release checkpoint | Dependencies or safety note |
|---:|---|---|
| 1 | Booking Service vertical slice, basic create/read/cancel/reschedule | Seeded account/vehicle/station/catalog/staff, real slot reservation, trusted local identity |
| 2 | Catalog and station configuration | Effective-dated master data, maintain Phase 1 compatibility |
| 3 | Corporate and individual account onboarding | Membership and billing profiles; no live corporate booking yet |
| 4 | Fleet vehicle management | Account association, vehicle uniqueness |
| 5 | Corporate bulk booking | Minimal seeded approved contract/rates, quota and credit policies; real atomic validation |
| 6 | Full validation and entitlement/credit logic | Promote seeded policy to configurable, tested deterministic rules |
| 7 | Complete capacity and staffing management | Concurrency, actual occupancy coordination, maintenance impact |
| 8 | Full authentication/authorization and security tests | Move to earliest phase for any shared/external environment |
| 9 | Work orders and inspections | Minimal charge posting and payment/handover stub only in local development; no real service release without operational payment controls |
| 10 | Governed contracts and commercial configuration | Replace seeded agreement policies without breaking snapshots |
| 11 | Invoicing and credit notes | Charge immutability, financial integration tests |
| 12 | Payments and reconciliation | External payment provider integration and finance approval before live retail |
| 13 | Production notifications | Outbox introduced with first durable event earlier; provider integration here |
| 14 | Reporting and KPI read models | Source reconciliation and scoped access |
| 15 | Loyalty, promotions and demand recommendations | Optional; explicit requirements approval before new capabilities |

**First development use case:** UC-01.01, create an individual booking. Implement a single Booking Service vertical slice with Clean Architecture: Domain (booking invariants), Application (use case, repository/transaction abstractions), Infrastructure (EF Core/SQL Server persistence), API (request validation and composition). Do not introduce CQRS, message broker or distributed transactions until justified. Introduce the outbox when the first external asynchronous event is required, and retain idempotency for every downstream consumer.

**Incremental testing:** unit tests for rules and lifecycle; SQL Server integration tests for concurrency/transactions; API authorization tests; end-to-end test for Metro Logistics; contract and architecture tests as services grow. The Harness should consume approved BR/CAP/UC/AT IDs in task prompts, validation gates and review artifacts. AI-generated changes must pass deterministic tests and human review; the Harness may propose changes to policies but cannot silently approve them.

## 11.3 Scope traceability

| Original workflow element | Use cases | Primary data model sections |
|---|---|---|
| Customer registration | UC-01.01 (seeded), UC-03.01–UC-03.03, UC-04.01, UC-08.01 | 6.3, 6.9 |
| Corporate agreement | UC-10.01, UC-10.02, UC-06.01 | 6.4 |
| Fleet registration | UC-04.01, UC-04.02 | 6.3 |
| Booking request | UC-01.01, UC-05.01 | 6.6 |
| Business validation | UC-06.01–UC-06.03 | 6.3–6.6, 6.8 |
| Capacity reservation | UC-07.01–UC-07.03 | 6.5–6.7 |
| Booking confirmation | UC-01.01, UC-05.01, UC-13.01 | 6.6, 6.9 |
| Vehicle check-in | UC-09.01 | 6.7 |
| Service execution | UC-09.02 | 6.7 |
| Quality inspection and completion | UC-09.03 | 6.7, 6.8 |
| Billing and invoicing | UC-11.01–UC-11.03 | 6.8 |
| Payment | UC-12.01–UC-12.03 | 6.8 |

# 12. Glossary and requirements governance

| Term | Meaning |
|---|---|
| Account | Customer relationship that owns bookings, entitlement and billing obligations |
| Fleet | Logical group of vehicles associated with a corporate account |
| Booking | Header grouping one retail or up to 50 corporate vehicle appointments for one station/date |
| Booking item | A single vehicle's specific service appointment and commercial snapshot |
| Bay | Physical position that can service one vehicle at a time |
| Capacity | Compatible, staffed, open bay-time available for appointments |
| Reservation | Scheduled claim on a bay for a contiguous duration |
| Entitlement | Contractual service allowance for an account or vehicle and period |
| Credit exposure | Unsettled receivables, unbilled charges and reserved commitments without duplication |
| Work order | Operational execution record for an individual booking item |
| Charge | Billable event, normally generated by successful service completion |
| Invoice | Financial document grouping one or more charges |
| Payment allocation | Portion of a settled receipt applied to an issued invoice |
| Outbox | Durable event record committed together with a business state change |
| Idempotency | Repeating the same operation has no additional unintended business effect |

## 12.1 Decisions requiring stakeholder review before real deployment

The baseline is concrete enough for companion application development. The five-car capacity, 50-vehicle limit and prior handbook scenario are retained; remaining policy decisions in Sections 2–5 and 9 are analyst-selected defaults, not facts about a real business. Before real operation, obtain owner approval for station physical layouts, staffing/qualification rules, durations and pricing, safety and quality procedures, contract and cancellation terms, tax and invoice compliance, payment/refund controls, privacy/retention and availability targets. The default zero tax is a sample configuration only. Future capabilities (subscriptions, franchise, insurance claims, multi-station bookings) need separate analysis.

## 12.2 Source and change control

- Project source: Enterprise AI Engineering Handbook — Complete Project Handover, Section 5 (running example) and Part VII (Business Domain and Solution Architecture); establishes nationwide washing/detailing company, customer categories and enterprise sample context.
- Conversation source: preceding Alpha Car Detailing business overview; establishes the thirteen-step workflow, corporate fleet example and fifteen-phase recommended development scope.
- User-specified decisions: maximum 50 vehicles per corporate booking; simultaneous station capacity of 5 cars.
- Analyst extension: detailed operating assumptions, domain entities, policy IDs, acceptance tests and phase dependencies in this document. No actual station operations, production database or complete chapter source files were independently audited. This is a logical requirements specification, not SQL DDL or completed implementation.

Proposed repository location: `alpha-car-detailing/docs/business/Alpha-Car-Detailing-Business-Requirements.md` (canonical file location after the approved documentation consolidation). Maintain changes via pull requests, update requirement IDs without reusing retired identifiers, and link acceptance tests and architecture decisions. Treat the approved revision as governed business knowledge for Instructions, Skills, Prompts and Harness runs.

---

**End of specification**
