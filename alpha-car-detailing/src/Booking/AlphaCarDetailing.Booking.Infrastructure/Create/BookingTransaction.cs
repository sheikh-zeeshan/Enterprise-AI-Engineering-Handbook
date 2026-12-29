using System.Data;
using AlphaCarDetailing.Booking.Application;
using AlphaCarDetailing.Booking.Domain.Bookings;
using Microsoft.Data.SqlClient;

namespace AlphaCarDetailing.Booking.Infrastructure;

internal sealed partial class BookingTransaction(SqlConnection connection, SqlTransaction transaction,
    BookingRequest? input, string key, byte[] hash, Amendment? amendment) : IBookingTransaction
{
    private BookingRequest request = input ?? new(Guid.Empty, Guid.Empty, Guid.Empty, DateTimeOffset.UnixEpoch);
    private string Operation => amendment?.Operation ?? "Create";
    public BookingRequest Target => request;
    public CurrentAppointment? Current { get; private set; }
    private Guid account;
    private Guid person;

    private static string ReadScript(string name)
    {
        var assembly = typeof(BookingTransaction).Assembly;
        using var stream = assembly.GetManifestResourceStream($"{typeof(BookingTransaction).Namespace}.Create.{name}.sql")
            ?? throw new InvalidOperationException($"Missing {name} SQL.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private static readonly string Quote = ReadScript("Quote");
    private static readonly string Availability = ReadScript("Availability");
    private static readonly string Confirm = ReadScript("Confirm");
    internal static readonly string View = ReadScript("View");

    private SqlCommand Command(string sql)
    {
        var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@account", SqlDbType.UniqueIdentifier).Value = account;
        command.Parameters.Add("@actor", SqlDbType.UniqueIdentifier).Value = person;
        command.Parameters.Add("@station", SqlDbType.UniqueIdentifier).Value = request.StationId;
        command.Parameters.Add("@vehicle", SqlDbType.UniqueIdentifier).Value = request.VehicleId;
        command.Parameters.Add("@service", SqlDbType.UniqueIdentifier).Value = request.ServiceId;
        command.Parameters.Add("@start", SqlDbType.DateTime2).Value = request.StartUtc.UtcDateTime;
        command.Parameters.Add("@key", SqlDbType.NVarChar, 128).Value = key;
        command.Parameters.Add("@operation", SqlDbType.NVarChar, 20).Value = Operation;
        return command;
    }

    private async Task LockAsync(string resource, CancellationToken token)
    {
        using var command = Command("""
            DECLARE @result int;
            EXEC @result = sys.sp_getapplock @Resource=@resource, @LockMode='Exclusive',
                @LockOwner='Transaction', @LockTimeout=5000;
            IF @result < 0 THROW 51040, 'Reservation lock unavailable', 1;
            """);
        command.Parameters.Add("@resource", SqlDbType.NVarChar, 255).Value = resource;
        await command.ExecuteNonQueryAsync(token);
    }

    public async Task<BookingResult?> ResolveAsync(string actor, CancellationToken token)
    {
        using var identity = Command(amendment == null ? """
            SELECT a.Id, p.Id FROM customer.Person p WITH (HOLDLOCK)
            JOIN customer.CustomerAccount a WITH (HOLDLOCK) ON a.PrimaryPersonId=p.Id
            WHERE p.LocalActorKey=@local AND p.IsActive=1 AND a.IsActive=1
            """ : """
            SELECT h.CustomerAccountId, p.Id
            FROM customer.Person p WITH (HOLDLOCK)
            JOIN booking.Booking h ON h.Id=@original
            JOIN customer.CustomerAccount a WITH (HOLDLOCK) ON a.Id=h.CustomerAccountId
            JOIN booking.BookingItem i ON i.BookingId=h.Id AND i.Id=@oldItem
            WHERE p.LocalActorKey=@local AND p.IsActive=1 AND a.IsActive=1
              AND ((@scope IS NULL AND a.PrimaryPersonId=p.Id) OR h.StationId=@scope)
            """);
        if (amendment != null)
        {
            identity.Parameters.Add("@original", SqlDbType.UniqueIdentifier).Value = amendment.BookingId;
            identity.Parameters.Add("@oldItem", SqlDbType.UniqueIdentifier).Value = amendment.ItemId;
            identity.Parameters.Add("@scope", SqlDbType.UniqueIdentifier).Value = (object?)amendment.StaffStation ?? DBNull.Value;
        }
        identity.Parameters.Add("@local", SqlDbType.NVarChar, 100).Value = actor;
        await using (var reader = await identity.ExecuteReaderAsync(token))
        {
            if (!await reader.ReadAsync(token))
                return amendment == null ? BookingResult.Error(401, "Unknown actor") : BookingResult.Error(404, "Booking not found");
            account = reader.GetGuid(0);
            person = reader.GetGuid(1);
            if (await reader.ReadAsync(token))
                return BookingResult.Error(401, "Ambiguous account");
        }

        await LockAsync($"{Operation.ToLowerInvariant()}:{account:N}:{key}", token);
        using var replay = Command("""
            SELECT PayloadHash, ResultCode, StoredResult FROM booking.RequestDeduplication
            WHERE CustomerAccountId=@account AND Operation=@operation AND IdempotencyKey=@key
            """);
        await using (var reader = await replay.ExecuteReaderAsync(token))
        {
            if (await reader.ReadAsync(token))
                return hash.SequenceEqual(reader.GetFieldValue<byte[]>(0))
                    ? new BookingResult(reader.GetInt16(1), reader.GetString(2))
                    : BookingResult.Error(409, "Idempotency key already used for another request");
        }

        if (amendment != null)
            return await LoadAppointmentAsync(amendment, token);

        await LockAsync($"vehicle:{request.VehicleId:N}", token);
        await LockAsync($"station:{request.StationId:N}", token);
        return null;
    }

    public async Task<TimeZoneInfo?> StationZoneAsync(CancellationToken token)
    {
        using var command = Command("SELECT TimeZoneId FROM station.Station WITH (HOLDLOCK) WHERE Id=@station AND IsActive=1");
        var id = await command.ExecuteScalarAsync(token) as string;
        return id == null ? null : TimeZoneInfo.FindSystemTimeZoneById(id);
    }

    public async Task<Offer?> QuoteAsync(DateOnly day, CancellationToken token)
    {
        using var command = Command(Quote);
        command.Parameters.Add("@day", SqlDbType.Date).Value = day;
        await using var row = await command.ExecuteReaderAsync(token);
        if (!await row.ReadAsync(token))
            return null;
        var offer = new Offer(row.GetGuid(0), row.GetGuid(1), row.GetGuid(2), row.GetString(3),
            row.GetInt16(4), row.GetString(5), row.GetString(6), row.GetString(7), row.GetDecimal(8), row.GetDecimal(9));
        return await row.ReadAsync(token) ? null : offer;
    }

    public async Task<List<StaffedSlot>> AvailabilityAsync(DateOnly day, TimeZoneInfo zone, Offer offer, CancellationToken token)
    {
        using var command = Command(Availability);
        command.Parameters.Add("@day", SqlDbType.Date).Value = day;
        command.Parameters.Add("@weekday", SqlDbType.TinyInt).Value = ((int)day.DayOfWeek + 6) % 7 + 1;
        command.Parameters.Add("@zone", SqlDbType.NVarChar, 128).Value = zone.Id;
        command.Parameters.Add("@qualification", SqlDbType.NVarChar, 48).Value = offer.Qualification;
        var slots = new List<StaffedSlot>();
        await using var reader = await command.ExecuteReaderAsync(token);
        while (await reader.ReadAsync(token))
            slots.Add(new(reader.GetGuid(0), reader.GetString(1), reader.GetString(2),
                new DateTimeOffset(reader.GetDateTime(3), TimeSpan.Zero)));
        return slots;
    }

    public async Task SaveAsync(Confirmation booking, DateOnly day, BookingResult result, CancellationToken token)
    {
        using var command = Command(Confirm + Environment.NewLine + Audit);
        AddChangeParameters(command, booking.BookingId == amendment?.BookingId ? "Reschedule" : "Replace", result);
        var values = command.Parameters;
        values.Add("@day", SqlDbType.Date).Value = day;
        values.Add("@end", SqlDbType.DateTime2).Value = booking.Window.EndUtc.UtcDateTime;
        values.Add("@booking", SqlDbType.UniqueIdentifier).Value = booking.BookingId;
        values.Add("@number", SqlDbType.NVarChar, 32).Value = booking.BookingNumber;
        values.Add("@bay", SqlDbType.UniqueIdentifier).Value = booking.Window.BayId;
        values.Add("@link", SqlDbType.UniqueIdentifier).Value = booking.Offer.LinkId;
        values.Add("@price", SqlDbType.UniqueIdentifier).Value = booking.Offer.PriceId;
        values.Add("@version", SqlDbType.UniqueIdentifier).Value = booking.Offer.VersionId;
        values.Add("@tax", SqlDbType.Decimal).Value = booking.Offer.Tax;
        await command.ExecuteNonQueryAsync(token);
    }
}
