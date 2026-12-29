IF @original IS NOT NULL
BEGIN
    DECLARE @status nvarchar(16) = CASE @kind WHEN 'Cancel' THEN 'Cancelled'
        WHEN 'Replace' THEN 'Replaced' ELSE 'Confirmed' END;
    IF @status <> 'Confirmed'
    BEGIN
        UPDATE booking.Booking SET Status=@status, UpdatedAtUtc=SYSUTCDATETIME()
        WHERE Id=@original AND Status='Confirmed';
        IF @@ROWCOUNT<>1 THROW 51042, 'Stale booking', 1;

        INSERT booking.BookingStatusHistory (BookingId,BookingItemId,ToStatus,ChangedByPersonId,Reason)
        VALUES (@original,@oldItem,@status,@actor,@reason);
    END;

    INSERT booking.BookingChange (BookingId,BookingItemId,ChangeType,ChangedByPersonId,
        ApprovedByPersonId,Reason,OldSnapshot,NewSnapshot)
    VALUES (@original,@oldItem,@kind,@actor,IIF(@approved=1,@actor,NULL),@reason,@old,
        (SELECT h.Id bookingId,i.Id itemId,h.Status status,h.StationId stationId,
            r.Id reservationId,r.StartUtc startUtc,r.EndUtc endUtc,r.BayId bayId,
            i.ServiceVersionId serviceVersionId,i.PriceVersionId priceVersionId,
            i.Currency currency,i.TotalSnapshot total
         FROM booking.Booking h JOIN booking.BookingItem i ON i.BookingId=h.Id
         LEFT JOIN booking.BayReservation r ON r.BookingItemId=i.Id AND r.ReleasedAtUtc IS NULL
         WHERE h.Id=@booking FOR JSON PATH, WITHOUT_ARRAY_WRAPPER));
END;

INSERT booking.RequestDeduplication (CustomerAccountId, Operation, IdempotencyKey, PayloadHash,
    ResultBookingId, ResultCode, StoredResult)
VALUES (@account, @operation, @key, @hash, @booking, @code, @result);
