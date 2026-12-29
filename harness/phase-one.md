# Phase 1 handoff

From the handbook root on Windows with .NET 10 and SQL Server LocalDB, run the validator with a committed revision. For checkpoint A, use the commit that adds this handoff or the subsequent reviewed baseline candidate.

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File harness/scripts/phase-one.ps1 -Revision HEAD
```

The runner pins the full SHA before cloning into a unique temporary checkout. The directory printed as Validator evidence contains revision.txt, commands.txt, per-step logs and the checkout. The SQL verifier builds its own disposable instance and removes it after tests. Stop on any nonzero result or tracked change. An unavailable database or runner blocks acceptance.

## Validator assignment

Run only the commands in the rehearsal script against the requested revision. Report the SHA, run directory, exit codes and test totals. Inspect the [matrix](../planning/Alpha-Phase-1-Plan.md#acceptance-tests-and-phase-completion) against the evidence. Report missing coverage to the owner and leave source untouched.

## First dispatch after owner acceptance

Lead starts at the exact SHA accepted at A and maps UC-01.01 to migration 001. Developer implements only the [create contract](../alpha-car-detailing/docs/booking-contract.md) in Booking, its tests and use-case documentation. Use the fixture arguments from the verifier and resolve IDs by actor and station code. Reviewer checks the diff for ownership, retry semantics and atomic capacity. Validator reruns the harness on the candidate plus the live matrix. Evaluator maps each criterion to logs and records gaps. Return the candidate SHA, changed paths and evidence to the owner for B. Stop for any schema change or business ambiguity.
