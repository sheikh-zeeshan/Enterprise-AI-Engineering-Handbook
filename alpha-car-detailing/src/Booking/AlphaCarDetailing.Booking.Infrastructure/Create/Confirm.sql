SET XACT_ABORT ON;
DECLARE @item uniqueidentifier=NEWID(), @reservation uniqueidentifier=NEWID();

IF @original=@booking
BEGIN
    SET @item=@oldItem;
    UPDATE booking.Booking SET RequestedStartUtc=@start, LatestFinishUtc=@end, UpdatedAtUtc=SYSUTCDATETIME()
    WHERE Id=@original AND Status='Confirmed';
END
ELSE
BEGIN
    INSERT booking.Booking (Id, BookingNumber, CustomerAccountId, StationId, RequestedByPersonId,
        ServiceLocalDate, RequestedStartUtc, LatestFinishUtc, Status, ReplacesBookingId)
    VALUES (@booking, @number, @account, @station, @actor, @day, @start, @end, 'Confirmed', @original);

    INSERT booking.BookingItem (Id, BookingId, CustomerAccountId, AccountVehicleId, VehicleId, PriceVersionId,
        ServiceVersionId, ServiceNameSnapshot, DurationMinutes, Currency, UnitPriceSnapshot,
        TaxRateSnapshot, TaxAmountSnapshot)
    SELECT @item, @booking, @account, @link, @vehicle, p.Id, sv.Id, s.Name, sv.DurationMinutes,
        p.Currency, p.UnitPrice, p.TaxRate, @tax
    FROM catalog.PriceVersion p
    JOIN catalog.ServiceVersion sv ON sv.Id=p.ServiceVersionId
    JOIN catalog.Service s ON s.Id=sv.ServiceId
    WHERE p.Id=@price AND sv.Id=@version;
END;

INSERT booking.BayReservation (Id, BookingItemId, BookingId, VehicleId, StationId, BayId, StartUtc, EndUtc, ReplacesReservationId)
VALUES (@reservation, @item, @booking, @vehicle, @station, @bay, @start, @end, IIF(@original=@booking,@previous,NULL));

INSERT booking.BayReservationSlot (ReservationId, BayId, VehicleId, TechnicianId, SlotStartUtc)
SELECT @reservation, @bay, @vehicle, TechnicianId, SlotStartUtc
FROM station.BayStaffingBlock
WHERE BayId=@bay AND SlotStartUtc>=@start AND SlotStartUtc<@end;
IF @@ROWCOUNT <> DATEDIFF(minute,@start,@end)/15 THROW 51041, 'Incomplete slot coverage', 1;

INSERT booking.BookingStatusHistory (BookingId, BookingItemId, ToStatus, ChangedByPersonId)
VALUES (@booking, @item, 'Confirmed', @actor);
