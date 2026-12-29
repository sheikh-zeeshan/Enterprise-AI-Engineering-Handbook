# Build and Test Guide

For Phase 1, work from `alpha-car-detailing` in `src/Booking` and `tests/Booking`. Use the [SQL Server verification guide](../../docs/booking-contract.md) and run `.\AlphaBaseline.cmd build` followed by `.\scripts\verify-booking.ps1` on Windows with .NET 10 and LocalDB. Only Booking owns appointment writes. Use the integration test and API endpoint skills for business slices.

```powershell
dotnet restore
dotnet build --no-restore
dotnet test --no-build
```

Run the Booking API:

```powershell
dotnet run --project src/Booking/AlphaCarDetailing.Booking.Api
```
