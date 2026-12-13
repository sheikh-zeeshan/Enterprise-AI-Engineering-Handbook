-- Read-only smoke check after migration 001 and before the first booking.
SET NOCOUNT ON;
IF DB_ID() <= 4 THROW 51100, 'Select the Phase 1 application database.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.AlphaSchemaMigration WHERE Revision = 1)
    THROW 51101, 'Missing migration 001.', 1;

DECLARE @expected TABLE (TableName nvarchar(128) PRIMARY KEY);
INSERT @expected VALUES
    (N'dbo.AlphaSchemaMigration'),
    (N'customer.Person'),
    (N'customer.CustomerAccount'),
    (N'catalog.VehicleType'),
    (N'customer.Vehicle'),
    (N'customer.AccountVehicle'),
    (N'catalog.Service'),
    (N'catalog.ServiceVersion'),
    (N'catalog.ServiceVehicleType'),
    (N'catalog.PriceVersion'),
    (N'station.Station'),
    (N'station.Bay'),
    (N'station.StationService'),
    (N'station.StationVehicleType'),
    (N'station.OpeningHours'),
    (N'station.Closure'),
    (N'station.Technician'),
    (N'station.TechnicianQualification'),
    (N'station.BayStaffingBlock'),
    (N'booking.Booking'),
    (N'booking.BookingItem'),
    (N'booking.BayReservation'),
    (N'booking.BayReservationSlot'),
    (N'booking.BookingStatusHistory'),
    (N'booking.BookingChange'),
    (N'booking.RequestDeduplication');
IF EXISTS (
    SELECT 1 FROM @expected AS e
    WHERE OBJECT_ID(e.TableName, 'U') IS NULL OR NOT EXISTS (
        SELECT 1 FROM sys.indexes AS i
        WHERE i.object_id = OBJECT_ID(e.TableName) AND i.is_primary_key = 1 AND i.is_disabled = 0
    )
) THROW 51102, 'A Phase 1 table or primary key is missing.', 1;
IF EXISTS (
    SELECT 1 FROM sys.foreign_keys
    WHERE (is_disabled = 1 OR is_not_trusted = 1)
        AND parent_object_id IN (SELECT OBJECT_ID(TableName) FROM @expected)
) THROW 51103, 'Disabled or untrusted foreign key.', 1;
IF EXISTS (
    SELECT 1 FROM sys.check_constraints
    WHERE (is_disabled = 1 OR is_not_trusted = 1)
        AND parent_object_id IN (SELECT OBJECT_ID(TableName) FROM @expected)
) THROW 51104, 'Disabled or untrusted check constraint.', 1;

IF (SELECT COUNT(*) FROM sys.indexes
    WHERE object_id = OBJECT_ID('booking.BayReservationSlot')
      AND name IN ('UX_Slot_ActiveBay', 'UX_Slot_ActiveTechnician', 'UX_Slot_ActiveVehicle')
      AND is_unique = 1 AND has_filter = 1 AND is_disabled = 0) <> 3
    THROW 51105, 'Missing active capacity indexes.', 1;

IF EXISTS (SELECT 1 FROM booking.Booking)
    OR EXISTS (SELECT 1 FROM booking.BookingItem)
    OR EXISTS (SELECT 1 FROM booking.BayReservation)
    OR EXISTS (SELECT 1 FROM booking.BayReservationSlot)
    OR EXISTS (SELECT 1 FROM booking.BookingStatusHistory)
    OR EXISTS (SELECT 1 FROM booking.BookingChange)
    OR EXISTS (SELECT 1 FROM booking.RequestDeduplication)
    THROW 51106, 'The baseline already contains booking transactions.', 1;

SELECT DB_NAME() AS DatabaseName, Revision, AppliedAtUtc,
    (SELECT COUNT(*) FROM @expected) AS VerifiedTables
FROM dbo.AlphaSchemaMigration WHERE Revision = 1;
