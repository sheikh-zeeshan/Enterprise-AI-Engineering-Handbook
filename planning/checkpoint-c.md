# Checkpoint C · Appointment lifecycle review

**Accepted by the owner on 2026-12-29** · `abfb66166909e5c444b0cff91fbf20ed28a28824`. P1-18 recorded the review in `4e041a0`. P1-19 records acceptance of the tested code. [Request examples](../alpha-car-detailing/docs/appointment-lifecycle.md) · [Accepted planner snapshot](snapshots/phase-1-checkpoint-c.json)

## Accepted project state

P1-19 closed on 2026-12-29. All 20 implementation tasks and all eight validation checks are complete. No use cases were added to or deferred from M1. UC-01.01 retains acceptance at B. The owner accepted UC-01.02 and UC-01.03 at C. Use [the roadmap](../ROADMAP.md#next-milestone--m2--catalog-and-station-configuration) for the next milestone.

The [frozen export](snapshots/phase-1-checkpoint-c.json) matches the [working board](task-board.json) at closure. The planner supplied default acceptance criteria and service owner keys, and expanded UC-06.01–03 into three future use cases. The export therefore contains 124 records instead of 122. All unrelated task statuses and notes were preserved. Re-importing the export produced the same data. Keep future edits in the working board.

## Reproduce the review

The owner approved `fb508f3` at checkpoint B. The changes to review are P1-16 at `9823dad` and P1-17 at `abfb661`. From the repository root on Windows with .NET 10 and SQL Server LocalDB, run

```powershell
git diff fb508f3..abfb661 -- alpha-car-detailing/src/Booking alpha-car-detailing/tests/Booking
powershell.exe -NoProfile -ExecutionPolicy Bypass -File harness/scripts/phase-one.ps1 -Revision abfb66166909e5c444b0cff91fbf20ed28a28824
```

The validator used run `AlphaRun-365e46a3818941828537f86612352483` in a fresh detached clone. The revision file matched the candidate and the working tree was clean after the run. The script prints its evidence directory. The directory is temporary. This report preserves the observed results and the acceptance mapping.

| Record | Result | Exit |
|---|---|---:|
| step-0.log | Release restore and build passed with zero warnings and errors | 0 |
| step-1.log | Full solution formatting passed without changes | 0 |
| step-2.log | Repository instructions passed | 0 |
| step-3.log | Repository skills passed | 0 |
| step-4.log | Isolated LocalDB, migration 001 applied twice, 74 fixture rows inserted then zero, regression suite passed and instance deleted | 0 |

**28 passed, 0 failed, 0 skipped.** Four architecture tests, five unit tests and 19 component tests ran on the same checkout. The component suite includes the HTTP health check, eight creation cases, one scoped view case and nine amendment cases. Use the harness for the live SQL cases. Standalone test discovery without BOOKING_TEST_SQL skips the database cases.

## Acceptance evidence

The [HTTP scenarios](../alpha-car-detailing/tests/Booking/AlphaCarDetailing.Booking.ComponentTests/CreateBookingTests.cs) exercise the API on an in-process host with a controlled clock and query a real SQL Server LocalDB instance. Test setup creates additional staffing dates, a second station and temporary failure triggers inside that database.

| Owner review | Result |
|---|---|
| UC-01.01 · Confirm, retry and compete | The [B matrix](checkpoint-b.md) reran successfully. Six matching retries produced one confirmation. Changed payload conflicted. Five compatible bays confirmed five of six requests. No overlapping vehicle was confirmed across stations. The final-insert failure rolled back. |
| UC-01.02 · BR-26 | Changing the catalog from 800 to 999 left the original item and total at 800. Repeated GET responses matched. Booking row counts and the database rowversion counter stayed fixed. A second customer saw the same 404 for missing and foreign IDs. |
| UC-01.03 · BR-19 and AT-14 | Exactly two hours before start, cancellation returned 200 with zero fee. Matching replay returned the same response. A new command could not release twice. Both slots were released and reused. A move just before cutoff succeeded. One second inside cutoff both customer operations returned 403. |
| Staff handling | Wrong account and wrong desk station were denied. A desk within scope could cancel or move an unstarted appointment. A recorded service start or arrival at the appointment start prevented further changes. SQL retained the actual person and reason. |
| Same station and local date | A 15-minute move overlapping the original window kept the booking, item and price. GET showed a released reservation followed by a linked active reservation, with the revised interval and change history. A stale cancellation did not release the new slots. |
| Failed replacement | A gap in staffing, loss of the last bay and an injected audit failure preserved the old reservation. SQL still showed two active slots. Releasing the competing reservation permitted a retry. An injected failure while retiring a cross-station original left no replacement header. |
| BR-27 and AT-27 · Replacement | A January-to-February move preserved the original total of 800. The new total of 900 required matching customer approval. Missing, stale and desk-supplied approvals failed. The new booking and item have distinct IDs. Both directions of the link, status, audit snapshots and release were checked. A same-date station transfer also produced a linked replacement. |
| Races and replay | Simultaneous cancellation and move against the same reservation yielded one 200, one 409, one audit row and the expected live slots. Repeating successful moves and cancellation recovered stored results. A changed request under the same key conflicted. |

## Diff review and remaining scope

- **P1-16** scoped the summary and its related records to the server-resolved active account. The read transaction selects item snapshots, ordered history, and reservation links without appointment writes.
- **P1-17** locks the original appointment and checks the reservation ID before releasing any capacity. The transaction acquires the vehicle and station locks in a consistent order, checks the target using the creation rules and commits history, audit and replay alongside capacity. Returning a rejection disposes the uncommitted release. The access check precedes replay.
- **Scope** covers the Phase 1 individual retail fixture. The month-boundary test exercises the linked retail appointment and historical charge. Corporate quota and credit transfers await later milestones. Staff authority is scoped by server configuration in Development. Production authentication and hosted CI execution have not been verified here.
- **Disposition** The owner accepted `abfb661` for the individual retail matrix. M0 and M1 are closed. UC-01.01, UC-01.02 and UC-01.03 are accepted. The next milestone is M2, Catalog and station configuration. Hosted CI and production identity remain outside the local verification evidence.
