-- A scalar nvarchar(max) keeps long FOR JSON results in a single row.
SELECT (
    SELECT h.Id AS bookingId, h.BookingNumber AS bookingNumber, h.Status AS status,
        h.ServiceLocalDate AS localDate, h.StationId AS stationId, station.Name AS stationName,
        station.TimeZoneId AS timeZoneId, h.ReplacesBookingId AS replacesBookingId,
        replacement.Id AS replacementBookingId, item.Currency AS currency, item.TotalSnapshot AS total,
        JSON_QUERY((
            SELECT i.Id AS itemId, i.VehicleId AS vehicleId, v.RegistrationNumber AS registration,
                i.ServiceVersionId AS serviceVersionId, i.PriceVersionId AS priceVersionId, i.ServiceNameSnapshot AS serviceName,
                i.DurationMinutes AS durationMinutes, i.UnitPriceSnapshot AS unitPrice,
                i.TaxRateSnapshot AS taxRate, i.TaxAmountSnapshot AS tax, i.TotalSnapshot AS total,
                JSON_QUERY((
                    SELECT r.Id AS reservationId, r.ReplacesReservationId AS replacesReservationId,
                        r.BayId AS bayId, r.StartUtc AT TIME ZONE 'UTC' AS startUtc,
                        r.EndUtc AT TIME ZONE 'UTC' AS endUtc, r.ReleasedAtUtc AT TIME ZONE 'UTC' AS releasedAtUtc
                    FROM booking.BayReservation r WHERE r.BookingItemId=i.Id
                    ORDER BY r.CreatedAtUtc, IIF(r.ReleasedAtUtc IS NULL,1,0), r.ReleasedAtUtc, r.Id FOR JSON PATH
                )) AS reservations
            FROM booking.BookingItem i JOIN customer.Vehicle v ON v.Id=i.VehicleId
            WHERE i.BookingId=h.Id AND i.CustomerAccountId=a.Id
            ORDER BY i.Id FOR JSON PATH
        )) AS items,
        JSON_QUERY((
            SELECT e.ToStatus AS status, e.OccurredAtUtc AT TIME ZONE 'UTC' AS occurredAtUtc, e.Reason AS reason
            FROM booking.BookingStatusHistory e WHERE e.BookingId=h.Id
            ORDER BY e.OccurredAtUtc, e.Id FOR JSON PATH
        )) AS history,
        JSON_QUERY((
            SELECT c.ChangeType AS operation, c.OccurredAtUtc AT TIME ZONE 'UTC' AS occurredAtUtc, c.Reason AS reason
            FROM booking.BookingChange c WHERE c.BookingId=h.Id
            ORDER BY c.OccurredAtUtc, c.Id FOR JSON PATH
        )) AS changes
    FROM customer.Person p
    JOIN customer.CustomerAccount a ON a.PrimaryPersonId=p.Id
    JOIN booking.Booking h ON h.CustomerAccountId=a.Id
    JOIN booking.BookingItem item ON item.BookingId=h.Id
    JOIN station.Station station ON station.Id=h.StationId
    LEFT JOIN booking.Booking replacement ON replacement.ReplacesBookingId=h.Id AND replacement.CustomerAccountId=a.Id
    WHERE p.LocalActorKey=@local AND p.IsActive=1 AND a.IsActive=1 AND h.Id=@id
    FOR JSON PATH, WITHOUT_ARRAY_WRAPPER
);
