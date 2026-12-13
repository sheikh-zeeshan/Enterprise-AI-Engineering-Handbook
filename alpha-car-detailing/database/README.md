# Phase 1 retail Booking database

[Migration 001](migrations/001-retail-booking.sql) creates the SQL Server model for UC-01.01 through UC-01.03. [Baseline verification](verify/001-baseline.sql) checks the schema before the first booking. The migration creates empty tables and records its revision in `dbo.AlphaSchemaMigration`.

## Apply and verify

From `alpha-car-detailing`, select a new, empty development database on your SQL Server instance. The example assumes an existing database named `AlphaCarDetailing_Phase1_Dev` on Windows LocalDB. Replace the server and database values for your installation. Use SQL Server 2016 or later for the JSON constraints.

```powershell
$server = '(localdb)\MSSQLLocalDB'
$database = 'AlphaCarDetailing_Phase1_Dev'
sqlcmd -S $server -d $database -E -b -i database/migrations/001-retail-booking.sql
if ($LASTEXITCODE) { throw 'Migration 001 failed.' }
sqlcmd -S $server -d $database -E -b -i database/verify/001-baseline.sql
if ($LASTEXITCODE) { throw 'Baseline verification failed.' }
```

Run the migration a second time against the same database. It should report that revision 001 is already applied. Record the verification result (database, revision, application time and table count) on P1-05. The script rejects a nonempty unversioned database and does not create, drop or select a database. The verification expects all Booking tables to be empty.

## Schema map

For SeedGenerator implementation, see the [Phase 1 table and seed guide](phase-1-table-and-seed-guide.md). It explains every table, gives a foreign-key-safe load order, and works through a bookable fixture with expected row counts.

| Owner | Tables | Role in Phase 1 |
|---|---|---|
| Customer | Person, CustomerAccount, Vehicle, AccountVehicle | Resolve the trusted local actor through the primary person. Verify the active account and vehicle association on the service date. |
| Catalog | VehicleType, Service, ServiceVersion, ServiceVehicleType, PriceVersion | Resolve a compatible package, effective retail price, tax and duration. |
| Station Operations | Station, Bay, StationService, StationVehicleType, OpeningHours, Closure, Technician, TechnicianQualification, BayStaffingBlock | Combine station-local hours, closures, compatible bays and published qualified shifts. Each staffing block covers one UTC quarter-hour. |
| Booking | Booking, BookingItem, BayReservation, BayReservationSlot, BookingStatusHistory, BookingChange, RequestDeduplication | Confirm one retail item, preserve its quoted price, assign staffed slots, and retain replay and amendment history. |

Application-generated GUIDs identify domain records. The seed tool should map its stable fixture codes to deterministic GUIDs, use the same IDs on repeat runs, and populate reference tables in foreign-key order. Use a second account and vehicle for denial tests, four standard bays and one detailing bay for capacity tests, and a fixed clock within the published coverage. Calendar dates and opening times are station-local. Stored intervals use UTC and exclude their end. Effective periods use an inclusive start and exclusive end. Tax rates are fractions. The application calculates and rounds tax to the currency's minor unit before persisting its snapshot.

## Use cases and integrity

| Use case | Write or read path | Acceptance evidence |
|---|---|---|
| UC-01.01 Create | Commit the account-scoped header, one item, quote snapshot, reservation, contiguous staffed slots, initial history and replay result together. | A 30-minute service occupies two slots. A competing vehicle, bay or technician claim loses without a partial booking. Identical replay returns the original result. Changed payload conflicts. |
| UC-01.02 View | Resolve the actor's account before looking up the booking. Join its item and price snapshot, appointment revisions, and history ordered by occurrence and ID. | The owner sees the booked price even after a catalog change. Another account cannot retrieve it. Reads leave capacity and status unchanged. |
| UC-01.03 Cancel or reschedule | Lock the booking and reservation. Stamp released slots and append status/change history. Within the same date and station retain the item. Across dates or stations link the replacement via `ReplacesBookingId`. | Exactly two hours before start qualifies for free self-service. A repeated cancellation releases once. An unsuccessful replacement rolls back, including any release of original capacity. |

The DDL enforces at most one item per retail header, one active reservation per item, explicit station/bay and account/vehicle relationships, and unique active slot claims. The application must enforce exactly one item at confirmation, full contiguous coverage, service/bay compatibility, effective-dated rules, no ambiguous active prices, the booking horizon and lead time, authorization, cutoff and legal state transitions. Use update locks or row versions on competing amendments. Writers set `UpdatedAtUtc` and append history/change records. A general update to reference data must preserve historical staffing blocks used by reservations. The seed writer should reject overlapping effective versions and shifts.

The owner review should confirm the trusted actor fixture, staff handling after cutoff, and the approval path for price-changing amendments before API implementation. Contract quotas and credit transfers apply to later corporate use cases. Actual workshop execution starts in Phase 9. The amendment path must reject an item with a recorded `ServiceStartedAtUtc`. The first local fixtures leave it empty. Staff handling after cutoff requires an explicit start check. Phase 9 will supply the authoritative execution workflow.

[Database ownership decision](../docs/adr/0003-phase-1-sql-server-and-schema-ownership.md) · [Booking transaction decision](../docs/adr/0004-atomic-booking-and-slot-reservations.md) · [Business requirements](../docs/business/Alpha-Car-Detailing-Business-Requirements.md)
