# Checkpoint B · Owner review

**Candidate** `fb508f3c5f1ab4849b7e377a3ef61ec08fe03870` · **Decision pending** · [Request and replay instructions](../alpha-car-detailing/docs/uc-01-01.md#p1-13--reproduce-a-confirmation)

The owner accepted `d52ee54` at A. P1-12 defined the assignment and P1-13 supplied the candidate. Run `AlphaRun-6b70ec8a321a4ed0ac96ad3d70172bb3` used a detached local clone of the candidate. The validator returned 0 and the checkout was clean afterward. The following evidence summarizes that run so the review can be repeated after temporary logs expire.

## Reproduce one confirmation

Run this from the repository root on Windows with .NET 10 and SQL Server LocalDB. The harness prints the new run directory. Open `revision.txt` to verify the SHA, `commands.txt` for exit codes and `step-4.log` for SQL and test totals. Plain dotnet test skips the live scenarios without the disposable database.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File harness/scripts/phase-one.ps1 -Revision fb508f3c5f1ab4849b7e377a3ef61ec08fe03870
```

The [confirmation case](../alpha-car-detailing/tests/Booking/AlphaCarDetailing.Booking.ComponentTests/CreateBookingTests.cs) submits the individual wash for the first seeded customer at 08:00 UTC on 15 January 2030. It checks the HTTP response and joins the stored rows by the returned ID. The [interactive example](../alpha-car-detailing/docs/uc-01-01.md) uses tomorrow instead, so the normal API clock can enforce the lead time.

| Local step | Evidence | Exit |
|---|---|---:|
| 0 · Release | Eight projects built without warnings or errors | 0 |
| 1 · Format | Verification without changes passed | 0 |
| 2 · Instructions | Four checks passed | 0 |
| 3 · Skills | Eight checks passed | 0 |
| 4 · SQL and tests | Reapplied migration 001. Seeded six customer vehicles with 74 inserts, then zero. All 18 tests passed, zero skipped or failed. LocalDB instance removed. | 0 |

The 18 tests comprise four architecture checks, five unit tests, the HTTP health test and eight API scenarios on live SQL Server. The [unit tests](../alpha-car-detailing/tests/Booking/AlphaCarDetailing.Booking.UnitTests/AppointmentWindowTests.cs) cover exact lead time, local-day boundaries, slot gaps and bay preference.

## Checkpoint B acceptance matrix

| Criterion | Observed result from HTTP and SQL | Disposition |
|---|---|---|
| UC-01.01 confirmation | HTTP 201. One confirmed header, item, reservation, history entry and stored result. The PKR 800 snapshot matches the quote. The two active slots start at 08:00 and 08:15 UTC, ending at 08:30. | Pass |
| BR-02, BR-05, BR-06 | Multiple vehicles and identity overrides rejected. Wrong ownership, invalid date, inactive service and off-grid time rejected. Unknown actor rejected. No extra Booking rows. The production host omits the fixture route. | Pass |
| BR-07 and CAP-03–05 | Closure, outside hours, missing final block, inactive staff and wrong qualifications could not confirm. A lost race offered a later start. | Pass |
| BR-16, AT-12, AT-13 | Six concurrent matching requests and a later replay returned identical 201 results. Changed input returned 409. Replaying the original still succeeded. One booking persisted. A second account used the same key independently. | Pass |
| CAP-01, AT-04 | Two customers competing for the last bay produced one 201 and one 409. Six independent requests produced five confirmations in five distinct bays and one conflict. | Pass |
| AT-08 | Overlapping requests for one vehicle at different stations with independent staff yielded one 201 and one 409. A second vehicle could use the losing station. | Pass |
| UC-01.01 rollback | A trigger injected failure on the last insert. HTTP 503 and unchanged counts across all six tables followed. Removing the trigger and retrying with the original key produced one 201. | Pass |

## Review disposition

Compared the candidate with checkpoint A. The diff adds the Booking endpoint, service, domain scheduling, embedded SQL, focused tests, handoff and tracking. It preserves migration 001 and the generator. The transaction resolves identity before account-scoped replay, locks the vehicle across stations and serializes allocation within each station. The write batch uses Booking tables only. Slot indexes are the final uniqueness check. The station lock trades throughput for correctness. The races exercise fixture-sized loads and give no production throughput estimate.

Local verification supports owner review. The actor is a loopback development fixture. Hosted PR execution remains unverified. View, cancellation and rescheduling await the next dispatch. Record acceptance or requested changes on P1-15 before proceeding.
