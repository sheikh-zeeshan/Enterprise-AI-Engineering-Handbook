using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AlphaCarDetailing.Booking.Domain.Bookings;

namespace AlphaCarDetailing.Booking.Application;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record BookingRequest(Guid VehicleId, Guid StationId, Guid ServiceId, DateTimeOffset StartUtc);

public sealed record BookingResult(int Code, string Body)
{
    public static BookingResult Error(int code, string reason, DateTimeOffset[]? alternatives = null) =>
        new(code, JsonSerializer.Serialize(new { reason, alternatives }));
}

public sealed record Offer(Guid LinkId, Guid VersionId, Guid PriceId, string Name, int Minutes,
    string BayType, string Qualification, string Currency, decimal Price, decimal Rate)
{
    public decimal Tax => decimal.Round(Price * Rate, 4, MidpointRounding.AwayFromZero);
}

public sealed record Confirmation(Guid BookingId, string BookingNumber, AppointmentWindow Window, Offer Offer);

public interface IBookingStore
{
    Task<BookingResult> ViewAsync(string actor, Guid bookingId, CancellationToken token);

    Task<BookingResult> ExecuteAsync(string actor, string key, byte[] hash, BookingRequest? request,
        Func<IBookingTransaction, Task<BookingResult>> execute, CancellationToken token, Amendment? amendment = null);
}

public interface IBookingTransaction
{
    CurrentAppointment? Current { get; }
    BookingRequest Target { get; }
    Task ReleaseAsync(CancellationToken token);
    Task CancelAsync(BookingResult result, CancellationToken token);
    Task<TimeZoneInfo?> StationZoneAsync(CancellationToken token);
    Task<Offer?> QuoteAsync(DateOnly day, CancellationToken token);
    Task<List<StaffedSlot>> AvailabilityAsync(DateOnly day, TimeZoneInfo zone, Offer offer, CancellationToken token);
    Task SaveAsync(Confirmation booking, DateOnly day, BookingResult result, CancellationToken token);
}

public sealed class CreateBooking(IBookingStore store, TimeProvider clock)
{
    public Task<BookingResult> ExecuteAsync(string actor, string key, BookingRequest request, CancellationToken token)
    {
        if (!ValidKey(key)
            || request.VehicleId == Guid.Empty || request.StationId == Guid.Empty || request.ServiceId == Guid.Empty
            || request.StartUtc == default || request.StartUtc.Offset != TimeSpan.Zero)
            return Task.FromResult(BookingResult.Error(400, "Invalid request or idempotency key"));

        var hash = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(request));
        return store.ExecuteAsync(actor, key, hash, request,
            transaction => AllocateAsync(transaction, request, token), token);
    }

    internal static bool ValidKey(string key) =>
        !string.IsNullOrWhiteSpace(key) && key.Length <= 128 && key.All(c => c >= '!' && c <= '~' && c != ',');

    internal async Task<BookingResult> AllocateAsync(IBookingTransaction transaction, BookingRequest request, CancellationToken token)
    {
        var zone = await transaction.StationZoneAsync(token);
        if (zone == null)
            return BookingResult.Error(422, "Unknown or inactive station");
        var start = request.StartUtc;
        if (!AppointmentWindow.Eligible(clock.GetUtcNow(), start, zone))
            return BookingResult.Error(422, "Use a UTC quarter hour with 60 minutes lead within 30 local days");

        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(start, zone).Date);
        var offer = await transaction.QuoteAsync(day, token);
        if (offer == null)
            return BookingResult.Error(422, "Ineligible vehicle, package or price");

        var current = transaction.Current;
        var moving = current != null && current.Day == day && current.StationId == request.StationId;
        if (current != null)
        {
            if (moving && current.StartUtc == start)
                return BookingResult.Error(409, "Already scheduled at this time");
            if (moving && current.VersionId != offer.VersionId)
                return BookingResult.Error(409, "The original service version is unavailable");
            if (moving)
                offer = offer with { Price = current.Price, Rate = current.Rate, Currency = current.Currency };
            else if (!current.Approves(offer))
            {
                return new BookingResult(409, JsonSerializer.Serialize(new
                {
                    reason = "Replacement requires customer approval of the current quote",
                    quote = new
                    {
                        serviceVersionId = offer.VersionId,
                        priceVersionId = offer.PriceId,
                        total = offer.Price + offer.Tax,
                        currency = offer.Currency
                    }
                }));
            }
        }

        var slots = await transaction.AvailabilityAsync(day, zone, offer, token);
        var choices = AppointmentWindow.Find(slots, offer.Minutes, offer.BayType)
            .DistinctBy(window => window.StartUtc).Take(3).ToArray();
        if (choices.Length == 0 || choices[0].StartUtc != start)
            return BookingResult.Error(409, "No capacity at the requested time", choices.Select(w => w.StartUtc).ToArray());

        var window = choices[0];
        var id = moving ? current!.BookingId : Guid.NewGuid();
        var confirmation = new Confirmation(id, moving ? current!.Number : id.ToString("N"), window, offer);
        var result = new BookingResult(current == null ? 201 : 200, JsonSerializer.Serialize(new
        {
            bookingId = id,
            bookingNumber = confirmation.BookingNumber,
            status = "Confirmed",
            startUtc = start,
            endUtc = window.EndUtc,
            currency = offer.Currency,
            unitPrice = offer.Price,
            tax = offer.Tax,
            total = offer.Price + offer.Tax
        }));
        await transaction.SaveAsync(confirmation, day, result, token);
        return result;
    }
}
