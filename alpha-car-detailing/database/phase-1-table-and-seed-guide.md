# Phase 1 table and seed guide

The first seed run should leave a customer able to request a booking and a station able to accept it. The first call to UC-01.01 then creates the appointment. In particular, a row in `station.BayStaffingBlock` means a qualified technician is available in a bay for 15 minutes. A row in `booking.BayReservationSlot` means a booking has claimed that capacity.

| SeedGenerator action | Tables | Expected starting state |
|---|---:|---|
| Read the migration revision | 1 | Migration 001 has inserted its own revision row. |
| Populate customer, catalog and station reference data | 18 | Populate 17 tables for the worked example. Use the eighteenth, `station.Closure`, for downtime scenarios. |
| Leave Booking transactions to the application | 7 | All seven tables are empty before the first API call. |

The SQL migration defines column types, defaults, lengths and constraints. The example below supplies development fixture values. [Migration 001](migrations/001-retail-booking.sql) · [Database setup](README.md)

## Reference tables in load order

Read the rows from top to bottom for one valid insertion order. **Rows** gives the expected count on a fresh database after applying the worked example once. For tables with a GUID primary key, assign a stable fixture GUID on first insert and reuse it on every run. For composite primary keys, the listed columns identify the row directly.

### Verify the migration

| Table | What one row means | SeedGenerator action | Rows |
|---|---|---|---:|
| `dbo.AlphaSchemaMigration` | One schema revision applied to this database. `Revision` is the primary key and `AppliedAtUtc` records the migration time. | Read and require revision 1 before loading fixtures. The migration owns the insert. | 1 |

### Identify the customer and vehicle

| Table | What one row means | What to seed and how to match it on a rerun | Rows |
|---|---|---|---:|
| `customer.Person` | A person the development application can resolve from a trusted local actor key. | Give each synthetic person a distinct `LocalActorKey`, such as `dev-customer-01`, and a `FullName`. The key is unique. | 2 |
| `customer.CustomerAccount` | The account that owns a booking and supplies its billing currency. | Create active accounts `CUSTOMER-01` and `CUSTOMER-02`. Match by unique `AccountNumber`. Set each `PrimaryPersonId` to its own person, supply a `DisplayName`, and use `PKR` for `BillingCurrency`. | 2 |
| `catalog.VehicleType` | A vehicle class used to decide which services, prices and stations apply. | Create one active type with unique `Code` of `CAR`. Both example vehicles can share it. | 1 |
| `customer.Vehicle` | A physical vehicle with its registration and vehicle class. | Create two active vehicles with `VehicleTypeId` pointing to `CAR`. Use distinct normalized plates, for example `LEA-1234` and `LEA-5678`. Match on the pair `RegistrationJurisdiction`, `RegistrationNumber`. | 2 |
| `customer.AccountVehicle` | An account's eligibility to book a specific vehicle during a date range. This row is how Booking proves the relationship. | Link each account to its own vehicle. Match on `CustomerAccountId`, `VehicleId`, `ValidFrom`. Make the link active on the service date. The first actor requesting the second vehicle supplies a denial test. | 2 |

### Define what can be sold and at what price

| Table | What one row means | What to seed and how to match it on a rerun | Rows |
|---|---|---|---:|
| `catalog.Service` | The stable identity of a service across changes to price or delivery requirements. | Create active service `SERVICE-01`, named Exterior wash. Match by unique `ServiceCode`. | 1 |
| `catalog.ServiceVersion` | One effective version of the service's duration, required bay type and technician qualification. | For `SERVICE-01`, create `VersionNumber = 1`, `DurationMinutes = 30`, `RequiredBayType = Standard` and `QualificationCode = WASH`. Match on `ServiceId` and `VersionNumber`. Duration must be a positive multiple of 15. | 1 |
| `catalog.ServiceVehicleType` | Permission to deliver a particular service version to a particular vehicle class. | Insert the composite key `ServiceVersionId`, `VehicleTypeId` for Exterior wash v1 and `CAR`. The price row references this exact pair. | 1 |
| `catalog.PriceVersion` | The effective retail price and tax rate for an eligible service-version and vehicle-type pair in one currency. | Match on `ServiceVersionId`, `VehicleTypeId`, `Currency`, `ValidFrom`. Use `UnitPrice = 800.0000` and `TaxRate = 0.000000` for this fixture. Tax is a fraction from 0 to 1. Ensure exactly one active rate covers the example date. | 1 |

### Publish the station's bookable capacity

| Table | What one row means | What to seed and how to match it on a rerun | Rows |
|---|---|---|---:|
| `station.Station` | A physical site with a timezone for interpreting local dates and opening hours. | Create active station `STATION-01`, named Alpha Central. Match by unique `StationCode`. For this Windows/.NET example use `Pakistan Standard Time` as `TimeZoneId`. | 1 |
| `station.Bay` | One physical service position belonging to a station. | Create `BAY-01` through `BAY-05` under Alpha Central. Set four to `Standard` and one to `Detailing`. The default policy permits standard work in the detailing bay. Match on `StationId`, `BayCode`. | 5 |
| `station.StationService` | A station's effective-dated offering of a service. | Enable Exterior wash at Alpha Central. The composite key is `StationId`, `ServiceId`, `ValidFrom`. It points to the stable service. The service date determines its applicable version. | 1 |
| `station.StationVehicleType` | A vehicle class accepted at a station. | Insert the composite key `StationId`, `VehicleTypeId` for Alpha Central and `CAR`. The service and station each have their own eligibility check. | 1 |
| `station.OpeningHours` | A recurring local opening interval on one weekday for an effective date range. | Seed 09:00–18:00 local for ISO weekdays 1–7 (Monday–Sunday). The key is `StationId`, `IsoWeekday`, `ValidFrom`, `LocalOpen`. Set `LocalClose` later than opening on the same day. | 7 |
| `station.Closure` | A UTC exception to normal hours for an entire station or one bay. | Leave empty for the successful booking. For a closure test, give the row a stable `Id`, a `Reason` and a positive UTC interval. A null `BayId` closes the whole station. A supplied bay must belong to that station. | 0 |
| `station.Technician` | One staff member available for assignment across staffing blocks. | Create five active technicians with unique `StaffCode` values `STAFF-01` through `STAFF-05` and synthetic display names. | 5 |
| `station.TechnicianQualification` | A qualification held by one technician. | Insert one `WASH` qualification per technician. The composite key is `TechnicianId`, `QualificationCode`. Use the same code required by the service version. | 5 |
| `station.BayStaffingBlock` | One published assignment of a qualified technician to a bay for one UTC quarter-hour. This is the capacity Booking can reserve. | Match on `BayId`, `SlotStartUtc`. For each of five bays, assign its own technician at 08:00, 08:15, 08:30 and 08:45 UTC. Supply their `QualificationCode`. A technician can cover only one bay at each start time. | 20 |

## Booking tables created by the use cases

The seed profile writes zero rows to the following tables. Their relationships explain why reference fixtures alone are sufficient to exercise create, view, cancel and reschedule.

| Table | What one row means | When it appears and what to verify |
|---|---|---|
| `booking.Booking` | The appointment header records the booking number, owning account, requesting person, station, local service date, requested UTC window and status. | UC-01.01 creates a `Confirmed` header. The number is unique. A cross-date or cross-station replacement links to the old header through `ReplacesBookingId` and must belong to the same account. |
| `booking.BookingItem` | The vehicle appointment and its confirmed service name, duration, price, tax and currency snapshot. | One successful retail booking has one item. Its association must match the vehicle and account. Its price version must match the service version. SQL computes `TotalSnapshot` from unit price plus tax amount. UC-01.02 reads these stored values after a catalog price changes. |
| `booking.BayReservation` | An assignment of that item to one bay for a UTC start/end interval. | Create one active reservation per item. An active row has null `ReleasedAtUtc`. Same-date, same-station rescheduling can retain the item and link the new reservation to the old one via `ReplacesReservationId`. |
| `booking.BayReservationSlot` | A booking's claim against one published quarter-hour of bay, technician and vehicle capacity. | A 30-minute wash consumes two contiguous rows. Each must match the reservation's bay and vehicle and a published staffing block's technician. Active claims are unique per bay/time, technician/time and vehicle/time across stations. Cancellation timestamps the release so another booking can use the capacity. |
| `booking.BookingStatusHistory` | One recorded transition for a booking and its item, including actor, time, resulting status and optional reason. | Confirmation appends the first row. Subsequent status transitions append more. Read by `OccurredAtUtc` and identity `Id` for a stable timeline. |
| `booking.BookingChange` | The reason for an amendment and its before/after JSON snapshots, with the acting person and any approver. | UC-01.03 records `Cancel`, `Reschedule` or `Replace` as appropriate. A `PriceAmendment` requires `ApprovedByPersonId`. Ordinary initial confirmation needs no amendment row. |
| `booking.RequestDeduplication` | The saved successful response to a specific account, operation and client key, with its payload hash and resulting booking. | Commit this row with a successful create, cancel or reschedule. Replaying the same payload returns the stored result. Reusing the key for a changed payload conflicts. The key is case-sensitive and the default expiry is 90 days. |

## Worked UC-01.01 fixture

Use a fixed test clock of **2030-01-15 06:00 UTC** and request **08:00–08:30 UTC** on that date. At Alpha Central that is 13:00–13:30 local, within the example opening hours. Give all effective-dated fixture rows `ValidFrom = 2030-01-01` and `ValidTo = NULL`. The five-bay example publishes just one hour of staffing, from 08:00 inclusive to 09:00 exclusive. Opening the station for the full day does not by itself make the rest of the day bookable.

1. Resolve `dev-customer-01` to its person, then to account `CUSTOMER-01`. Its active account–vehicle link identifies the eligible car.
2. Follow `SERVICE-01` to v1, the `CAR` compatibility row and the effective PKR rate. The expected quote for one wash is **PKR 800.00** with zero fixture tax.
3. At one compatible bay, find a qualified assignment at both 08:00 and 08:15 UTC. Five bays × four quarter-hours gives **20 staffing rows**. The database still has **zero reservations** after seeding.
4. Once the endpoint exists, submit the booking with a fixed idempotency key. Expect one header, one item, one active reservation, two active reservation slots, one initial status history row and one replay record. Repeat the request and check that these counts stay the same.

## Implementing repeatable runs

- **Map the existing preview to SQL.** The console currently emits strings such as `CUSTOMER-01` and `STATION-01`. Store those as `AccountNumber` and `StationCode`, and resolve their GUIDs for foreign keys. Represent a vehicle's preview `CustomerId` through `customer.AccountVehicle`. Expand each shift into aligned staffing blocks within the station's operating window. [Current SeedGenerator](../tools/AlphaCarDetailing.SeedGenerator/Program.cs)
- **Separate fixture identity from generated names.** Keep a fixed GUID map or derive GUIDs from a stable namespace and fixture key. Use seeded Bogus output for names. Resolve existing natural keys on rerun. Report a key/ID mismatch before writing dependent rows.
- **Keep reruns quiet.** Perform the reference-data writes in one transaction. Insert missing rows and compare existing values before issuing updates. SQL Server generates `VersionStamp`. An unnecessary update changes it. Where present, allow creation timestamp defaults on insert and set `UpdatedAtUtc` on a real change.
- **Check the result twice.** Dry run should produce the planned counts without writing. On a fresh development database, apply the same profile and fixed clock twice. Compare IDs, counts, actor-to-vehicle links, effective prices and staffing blocks. Revision 001 checks individual date ranges. The generator should also check that fixture ranges do not overlap and that exactly one rate applies. Run the repository's pre-booking check before issuing the first booking request. [Baseline verification SQL](verify/001-baseline.sql)
