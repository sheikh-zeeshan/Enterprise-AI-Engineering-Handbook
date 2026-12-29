# AI Agent Instructions

For Phase 1, work from `alpha-car-detailing` in `src/Booking` and `tests/Booking`. Use the [SQL Server verification guide](docs/booking-contract.md) and run `.\AlphaBaseline.cmd build` followed by `.\scripts\verify-booking.ps1` on Windows with .NET 10 and LocalDB. Only Booking owns appointment writes. Use the integration test and API endpoint skills for business slices.

1. Discover the repository before modifying it.
2. Make focused changes within the current task scope.
3. Follow `/instructions/architecture.md`, `/instructions/coding-standards.md`, and `/instructions/testing.md`.
4. Keep domain behavior out of API endpoints and EF Core configurations.
5. Use direct application services for the current baseline; CQRS is deferred.
6. Do not remove tests or weaken validation to obtain a passing build.
7. Report files changed, validation commands, results, assumptions, and remaining risks.
