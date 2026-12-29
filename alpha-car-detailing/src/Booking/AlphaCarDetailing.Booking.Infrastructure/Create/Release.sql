SET XACT_ABORT ON;
DECLARE @now datetime2(3)=SYSUTCDATETIME();
UPDATE booking.BayReservationSlot SET ReleasedAtUtc=@now
WHERE ReservationId=@previous AND ReleasedAtUtc IS NULL;
IF @@ROWCOUNT=0 THROW 51042, 'Appointment already released', 1;
UPDATE booking.BayReservation SET ReleasedAtUtc=@now, UpdatedAtUtc=@now
WHERE Id=@previous AND ReleasedAtUtc IS NULL;
IF @@ROWCOUNT<>1 THROW 51042, 'Reservation missing', 1;
