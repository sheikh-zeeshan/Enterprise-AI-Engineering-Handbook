using System.Data;
using AlphaCarDetailing.Booking.Application;
using Microsoft.Data.SqlClient;

namespace AlphaCarDetailing.Booking.Infrastructure;

internal sealed partial class BookingTransaction
{
    private Guid previous;
    private string oldSnapshot = "";
    private static readonly string Release = ReadScript("Release");
    private static readonly string Audit = ReadScript("Audit");

    private async Task<BookingResult?> LoadAppointmentAsync(Amendment change, CancellationToken token)
    {
        await LockAsync($"appointment:{change.BookingId:N}", token);
        using var command = Command("""
            SELECT h.BookingNumber,h.StationId,h.ServiceLocalDate,r.StartUtc,i.ServiceStartedAtUtc,
                i.ServiceVersionId,i.PriceVersionId,i.Currency,i.UnitPriceSnapshot,i.TaxRateSnapshot,
                i.VehicleId,sv.ServiceId,r.Id,
                (SELECT h.Id bookingId,i.Id itemId,h.Status status,h.StationId stationId,
                    r.Id reservationId,r.StartUtc startUtc,r.EndUtc endUtc,r.BayId bayId,
                    i.ServiceVersionId serviceVersionId,i.PriceVersionId priceVersionId,
                    i.Currency currency,i.TotalSnapshot total FOR JSON PATH, WITHOUT_ARRAY_WRAPPER)
            FROM booking.Booking h WITH (UPDLOCK,HOLDLOCK)
            JOIN booking.BookingItem i WITH (UPDLOCK,HOLDLOCK) ON i.BookingId=h.Id
            JOIN booking.BayReservation r WITH (UPDLOCK,HOLDLOCK) ON r.BookingItemId=i.Id
            JOIN catalog.ServiceVersion sv WITH (HOLDLOCK) ON sv.Id=i.ServiceVersionId
            WHERE h.Id=@original AND i.Id=@oldItem AND h.CustomerAccountId=@account
                AND h.Status='Confirmed' AND r.ReleasedAtUtc IS NULL AND r.Id=@previous
            """);
        command.Parameters.Add("@original", SqlDbType.UniqueIdentifier).Value = change.BookingId;
        command.Parameters.Add("@oldItem", SqlDbType.UniqueIdentifier).Value = change.ItemId;
        command.Parameters.Add("@previous", SqlDbType.UniqueIdentifier).Value = change.ReservationId;
        await using (var row = await command.ExecuteReaderAsync(token))
        {
            if (!await row.ReadAsync(token))
                return BookingResult.Error(409, "Appointment is no longer current");
            var station = row.GetGuid(1);
            Current = new(change.BookingId, row.GetString(0), station, row.GetFieldValue<DateOnly>(2),
                new DateTimeOffset(row.GetDateTime(3), TimeSpan.Zero), !row.IsDBNull(4),
                row.GetGuid(5), row.GetGuid(6), row.GetString(7), row.GetDecimal(8), row.GetDecimal(9),
                change.Target?.Approval, change.StaffStation != null);
            previous = row.GetGuid(12);
            oldSnapshot = row.GetString(13);
            request = new(row.GetGuid(10), change.Target?.StationId ?? station,
                row.GetGuid(11), change.Target?.StartUtc ?? Current.StartUtc);
        }

        if (change.StaffStation != null && request.StationId != change.StaffStation)
            return BookingResult.Error(403, "Outside station scope");

        await LockAsync($"vehicle:{request.VehicleId:N}", token);
        // Opposite-direction moves always acquire station resources in the same order.
        foreach (var station in new[] { Current.StationId, request.StationId }.Distinct().Order())
            await LockAsync($"station:{station:N}", token);
        return null;
    }

    public async Task ReleaseAsync(CancellationToken token)
    {
        using var command = Command(Release);
        command.Parameters.Add("@previous", SqlDbType.UniqueIdentifier).Value = previous;
        await command.ExecuteNonQueryAsync(token);
    }

    private void AddChangeParameters(SqlCommand command, string kind, BookingResult result)
    {
        var values = command.Parameters;
        values.Add("@hash", SqlDbType.Binary, 32).Value = hash;
        values.Add("@result", SqlDbType.NVarChar, -1).Value = result.Body;
        values.Add("@code", SqlDbType.SmallInt).Value = result.Code;
        values.Add("@original", SqlDbType.UniqueIdentifier).Value = (object?)amendment?.BookingId ?? DBNull.Value;
        values.Add("@oldItem", SqlDbType.UniqueIdentifier).Value = (object?)amendment?.ItemId ?? DBNull.Value;
        values.Add("@previous", SqlDbType.UniqueIdentifier).Value = previous;
        values.Add("@kind", SqlDbType.NVarChar, 20).Value = kind;
        values.Add("@reason", SqlDbType.NVarChar, 250).Value = (object?)amendment?.Reason ?? DBNull.Value;
        values.Add("@old", SqlDbType.NVarChar, -1).Value = oldSnapshot;
        var approval = amendment?.Target?.Approval;
        values.Add("@approved", SqlDbType.Bit).Value = kind == "Replace" && approval != null && Current?.Staff == false;
    }

    public async Task CancelAsync(BookingResult result, CancellationToken token)
    {
        using var command = Command(Audit);
        AddChangeParameters(command, "Cancel", result);
        command.Parameters.Add("@booking", SqlDbType.UniqueIdentifier).Value = amendment!.BookingId;
        await command.ExecuteNonQueryAsync(token);
    }
}
