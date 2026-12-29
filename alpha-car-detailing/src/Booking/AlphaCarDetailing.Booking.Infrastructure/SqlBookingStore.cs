using System.Data;
using AlphaCarDetailing.Booking.Application;
using Microsoft.Data.SqlClient;

namespace AlphaCarDetailing.Booking.Infrastructure;

public sealed class SqlBookingStore(string? connectionString) : IBookingStore
{
    public async Task<BookingResult> ViewAsync(string actor, Guid bookingId, CancellationToken token)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return BookingResult.Error(503, "Booking database unavailable");

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(token);
            await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.RepeatableRead, token);
            using var query = new SqlCommand(BookingTransaction.View, connection, transaction);
            query.Parameters.Add("@local", SqlDbType.NVarChar, 100).Value = actor;
            query.Parameters.Add("@id", SqlDbType.UniqueIdentifier).Value = bookingId;
            var json = await query.ExecuteScalarAsync(token) as string;
            await transaction.CommitAsync(token);
            return string.IsNullOrEmpty(json) ? BookingResult.Error(404, "Booking not found") : new BookingResult(200, json);
        }
        catch (SqlException)
        {
            return BookingResult.Error(503, "Booking database unavailable");
        }
    }

    public async Task<BookingResult> ExecuteAsync(string actor, string key, byte[] hash, BookingRequest? request,
        Func<IBookingTransaction, Task<BookingResult>> execute, CancellationToken token, Amendment? amendment = null)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return BookingResult.Error(503, "Booking database unavailable");

        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await using var connection = new SqlConnection(connectionString);
                await connection.OpenAsync(token);
                await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(token);
                var session = new BookingTransaction(connection, transaction, request, key, hash, amendment);
                var replay = await session.ResolveAsync(actor, token);
                if (replay != null)
                    return replay;

                var result = await execute(session);
                if (result.Code is 200 or 201)
                    await transaction.CommitAsync(token);
                return result;
            }
            catch (SqlException error) when (error.Number is 1205 or 2601 or 2627 or 51040)
            {
                // Disposal has rolled the entire attempt back. Re-read replay and capacity on a fresh connection.
                if (attempt >= 2)
                    return BookingResult.Error(409, "Concurrent reservation conflict");
                await Task.Delay(TimeSpan.FromMilliseconds(20 * (attempt + 1)), token);
            }
            catch (SqlException)
            {
                return BookingResult.Error(503, "Booking database unavailable");
            }
        }
    }
}
