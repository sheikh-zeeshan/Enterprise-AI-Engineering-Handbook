# Claude Repository Instructions

For Phase 1, work from `alpha-car-detailing` in `src/Booking` and `tests/Booking`. Use the [SQL Server verification guide](docs/booking-contract.md) and run `.\AlphaBaseline.cmd build` followed by `.\scripts\verify-booking.ps1` on Windows with .NET 10 and LocalDB. Only Booking owns appointment writes. Use the integration test and API endpoint skills for business slices.

Before editing, read `AGENTS.md`, the nearest scoped instruction file, and relevant documents under `/instructions`.

Do not introduce CQRS, MediatR, an event broker, authentication, containers, or new infrastructure unless the current task explicitly requests it. Preserve Clean Architecture dependency direction. Run build and tests and report evidence.
