using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using AlphaCarDetailing.Booking.Domain.Bookings;

namespace AlphaCarDetailing.Booking.Application;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Cancellation(Guid ReservationId, string Reason);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Reschedule(Guid ReservationId, string Reason, Guid StationId, DateTimeOffset StartUtc,
    Approval? Approval = null);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed record Approval(Guid ServiceVersionId, Guid PriceVersionId, decimal Total, string Currency);

public sealed record Amendment(Guid BookingId, Guid ItemId, Guid ReservationId, string Reason, Reschedule? Target,
    Guid? StaffStation)
{
    public string Operation => Target == null ? "Cancel" : "Reschedule";
}

public sealed record CurrentAppointment(Guid BookingId, string Number, Guid StationId, DateOnly Day,
    DateTimeOffset StartUtc, bool Started, Guid VersionId, Guid PriceId, string Currency, decimal Price, decimal Rate,
    Approval? Approval, bool Staff)
{
    public bool Approves(Offer offer)
    {
        if (offer.VersionId == VersionId && offer.PriceId == PriceId && offer.Price == Price
            && offer.Rate == Rate && offer.Currency == Currency)
            return true;
        return !Staff && Approval == new Approval(offer.VersionId, offer.PriceId, offer.Price + offer.Tax, offer.Currency);
    }
}

public sealed class AmendBooking(IBookingStore store, CreateBooking create, TimeProvider clock)
{
    public Task<BookingResult> ExecuteAsync(string actor, string key, Amendment change, CancellationToken token)
    {
        var target = change.Target;
        if (!CreateBooking.ValidKey(key) || change.ReservationId == Guid.Empty
            || string.IsNullOrWhiteSpace(change.Reason) || change.Reason.Length > 250
            || (target != null && (target.StationId == Guid.Empty || target.StartUtc == default
                || target.StartUtc.Offset != TimeSpan.Zero)))
            return Task.FromResult(BookingResult.Error(400, "Invalid amendment, reason or idempotency key"));

        var hash = SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(new { actor, change }));
        return store.ExecuteAsync(actor, key, hash, null, async session =>
        {
            var original = session.Current!;
            var permission = ChangePolicy.Check(clock.GetUtcNow(), original.StartUtc, original.Started, original.Staff);
            if (permission == ChangePermission.Started)
                return BookingResult.Error(409, "Appointment already started");
            if (permission == ChangePermission.StaffRequired)
                return BookingResult.Error(403, "Contact station staff within two hours of the appointment");

            // Only this transaction sees the provisional release. A rejection disposes it without committing.
            await session.ReleaseAsync(token);
            if (target != null)
                return await create.AllocateAsync(session, session.Target, token);

            var result = new BookingResult(200, JsonSerializer.Serialize(new
            {
                bookingId = change.BookingId,
                itemId = change.ItemId,
                status = "Cancelled",
                fee = 0m,
                currency = original.Currency
            }));
            await session.CancelAsync(result, token);
            return result;
        }, token, change);
    }
}
