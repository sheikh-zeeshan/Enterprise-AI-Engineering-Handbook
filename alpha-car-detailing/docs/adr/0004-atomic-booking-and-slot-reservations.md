# ADR 0004 — Atomic retail booking and staffed slot reservations

## Status
Accepted

<!-- Proposed for owner review under P1-02 and concurrency validation under P1-14. -->

## Context

Two customers can see the last available bay at the same time. Retries can arrive after a successful commit whose response was lost. A failed reschedule must leave the original appointment usable. These cases apply to UC-01.01 and UC-01.03. UC-01.02 must return consistent, account-scoped details.

## Decision

Represent the schedule as aligned, half-open 15-minute UTC slots. A reservation identifies one bay and one vehicle. Each slot references a published bay/technician assignment. Filtered unique indexes on active slots protect the bay, technician and vehicle independently. The vehicle key spans stations. Retain released slot rows for history.

Use one short SQL transaction per create or amendment. Resolve the account from the trusted actor. Serialize requests on the account, operation and idempotency key using the indexed key range (for example, a serializable lookup with update locks). Recheck eligibility, effective price and staffed capacity inside the transaction. Store a hash of the canonical request and the original successful response. Identical retries return that response. A changed payload conflicts. On a constraint or concurrency failure, roll back the complete attempt before rechecking a retry or reporting a conflict.

For cancellation and rescheduling, serialize changes to the original appointment and check its current state and cutoff. Same-station, same-date moves retain the item and create a replacement reservation. Cross-date or cross-station moves create a linked replacement booking and retire the original in the same transaction. Append history and preserve approved price snapshots.

## Consequences

An availability response can become stale before commit. The unique indexes handle simultaneous claims even when availability reads overlap. The application must still verify every slot in the assigned interval and record status, release, approval and replay data in the same transaction. SQL integration tests must race independent connections, inject failure during replacement, and verify the original reservation survives.

[Phase 1 acceptance matrix](../../../planning/Alpha-Phase-1-Plan.md#acceptance-tests-and-phase-completion)
