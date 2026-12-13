-- Apply to a new, explicitly selected development database. See ../README.md.
SET NOCOUNT ON;
SET XACT_ABORT ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

IF DB_ID() <= 4 THROW 51000, 'Select an empty application database.', 1;
BEGIN TRY
    BEGIN TRANSACTION;
    DECLARE @lock int, @applied bit = 0;
    EXEC @lock = sys.sp_getapplock @Resource = 'AlphaCarDetailing.SchemaMigration',
        @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 10000;
    IF @lock < 0 THROW 51001, 'Could not acquire the migration lock.', 1;
    IF OBJECT_ID(N'dbo.AlphaSchemaMigration', N'U') IS NOT NULL
        EXEC sys.sp_executesql N'SELECT @found = 1 FROM dbo.AlphaSchemaMigration WHERE Revision = 1',
            N'@found bit OUTPUT', @found = @applied OUTPUT;
    IF @applied = 1
    BEGIN
        COMMIT;
        PRINT 'Phase 1 migration 001 already applied.';
        RETURN;
    END;
    IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0)
        THROW 51002, 'Migration 001 requires an empty database on first application.', 1;

    CREATE TABLE dbo.AlphaSchemaMigration (
        Revision int PRIMARY KEY,
        AppliedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME()
    );
    IF SCHEMA_ID('customer') IS NULL EXEC(N'CREATE SCHEMA customer AUTHORIZATION dbo');
    IF SCHEMA_ID('catalog') IS NULL EXEC(N'CREATE SCHEMA catalog AUTHORIZATION dbo');
    IF SCHEMA_ID('station') IS NULL EXEC(N'CREATE SCHEMA station AUTHORIZATION dbo');
    IF SCHEMA_ID('booking') IS NULL EXEC(N'CREATE SCHEMA booking AUTHORIZATION dbo');

    CREATE TABLE customer.Person (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        FullName nvarchar(150) NOT NULL,
        LocalActorKey nvarchar(100) NOT NULL UNIQUE,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL
    );

    CREATE TABLE customer.CustomerAccount (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        AccountNumber nvarchar(32) NOT NULL UNIQUE,
        PrimaryPersonId uniqueidentifier NOT NULL,
        DisplayName nvarchar(150) NOT NULL,
        BillingCurrency char(3) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (PrimaryPersonId) REFERENCES customer.Person (Id)
    );

    CREATE TABLE catalog.VehicleType (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        Code nvarchar(48) NOT NULL UNIQUE,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL
    );

    CREATE TABLE customer.Vehicle (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        RegistrationNumber nvarchar(20) NOT NULL,
        RegistrationJurisdiction nvarchar(20) NOT NULL,
        VehicleTypeId uniqueidentifier NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        UNIQUE (RegistrationJurisdiction, RegistrationNumber),
        FOREIGN KEY (VehicleTypeId) REFERENCES catalog.VehicleType (Id)
    );

    CREATE TABLE customer.AccountVehicle (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        CustomerAccountId uniqueidentifier NOT NULL,
        VehicleId uniqueidentifier NOT NULL,
        ValidFrom date NOT NULL,
        ValidTo date NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (CustomerAccountId) REFERENCES customer.CustomerAccount (Id),
        FOREIGN KEY (VehicleId) REFERENCES customer.Vehicle (Id),
        UNIQUE (CustomerAccountId, VehicleId, ValidFrom),
        UNIQUE (Id, CustomerAccountId, VehicleId),
        CHECK (ValidTo IS NULL OR ValidFrom < ValidTo)
    );

    CREATE TABLE catalog.Service (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        ServiceCode nvarchar(48) NOT NULL UNIQUE,
        Name nvarchar(100) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL
    );

    CREATE TABLE catalog.ServiceVersion (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        ServiceId uniqueidentifier NOT NULL,
        VersionNumber int NOT NULL,
        DurationMinutes smallint NOT NULL,
        RequiredBayType nvarchar(16) NOT NULL,
        QualificationCode nvarchar(48) NOT NULL,
        ValidFrom date NOT NULL,
        ValidTo date NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (ServiceId) REFERENCES catalog.Service (Id),
        UNIQUE (ServiceId, VersionNumber),
        CHECK (RequiredBayType IN ('Standard','Detailing')),
        CHECK (VersionNumber > 0 AND DurationMinutes > 0 AND DurationMinutes % 15 = 0),
        CHECK (ValidTo IS NULL OR ValidFrom < ValidTo)
    );

    CREATE TABLE catalog.ServiceVehicleType (
        ServiceVersionId uniqueidentifier NOT NULL,
        VehicleTypeId uniqueidentifier NOT NULL,
        PRIMARY KEY (ServiceVersionId, VehicleTypeId),
        FOREIGN KEY (ServiceVersionId) REFERENCES catalog.ServiceVersion (Id),
        FOREIGN KEY (VehicleTypeId) REFERENCES catalog.VehicleType (Id)
    );

    CREATE TABLE catalog.PriceVersion (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        ServiceVersionId uniqueidentifier NOT NULL,
        VehicleTypeId uniqueidentifier NOT NULL,
        Currency char(3) NOT NULL,
        UnitPrice decimal(19,4) NOT NULL,
        TaxRate decimal(9,6) NOT NULL,
        ValidFrom date NOT NULL,
        ValidTo date NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (ServiceVersionId, VehicleTypeId) REFERENCES catalog.ServiceVehicleType (ServiceVersionId, VehicleTypeId),
        UNIQUE (ServiceVersionId, VehicleTypeId, Currency, ValidFrom),
        UNIQUE (Id, ServiceVersionId),
        CHECK (UnitPrice >= 0 AND TaxRate BETWEEN 0 AND 1),
        CHECK (ValidTo IS NULL OR ValidFrom < ValidTo)
    );

    CREATE TABLE station.Station (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        StationCode nvarchar(48) NOT NULL UNIQUE,
        Name nvarchar(100) NOT NULL,
        TimeZoneId nvarchar(128) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL
    );

    CREATE TABLE station.Bay (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        StationId uniqueidentifier NOT NULL,
        BayCode nvarchar(48) NOT NULL,
        BayType nvarchar(16) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        UNIQUE (StationId, BayCode),
        UNIQUE (Id, StationId),
        CHECK (BayType IN ('Standard','Detailing'))
    );

    CREATE TABLE station.StationService (
        StationId uniqueidentifier NOT NULL,
        ServiceId uniqueidentifier NOT NULL,
        ValidFrom date NOT NULL,
        ValidTo date NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        PRIMARY KEY (StationId, ServiceId, ValidFrom),
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        FOREIGN KEY (ServiceId) REFERENCES catalog.Service (Id),
        CHECK (ValidTo IS NULL OR ValidFrom < ValidTo)
    );

    CREATE TABLE station.StationVehicleType (
        StationId uniqueidentifier NOT NULL,
        VehicleTypeId uniqueidentifier NOT NULL,
        PRIMARY KEY (StationId, VehicleTypeId),
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        FOREIGN KEY (VehicleTypeId) REFERENCES catalog.VehicleType (Id)
    );

    CREATE TABLE station.OpeningHours (
        StationId uniqueidentifier NOT NULL,
        IsoWeekday tinyint NOT NULL,
        LocalOpen time(0) NOT NULL,
        LocalClose time(0) NOT NULL,
        ValidFrom date NOT NULL,
        ValidTo date NULL,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        PRIMARY KEY (StationId, IsoWeekday, ValidFrom, LocalOpen),
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        CHECK (IsoWeekday BETWEEN 1 AND 7 AND LocalOpen < LocalClose),
        CHECK (ValidTo IS NULL OR ValidFrom < ValidTo)
    );

    CREATE TABLE station.Closure (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        StationId uniqueidentifier NOT NULL,
        BayId uniqueidentifier NULL,
        StartUtc datetime2(0) NOT NULL,
        EndUtc datetime2(0) NOT NULL,
        Reason nvarchar(200) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        FOREIGN KEY (BayId, StationId) REFERENCES station.Bay (Id, StationId),
        CHECK (StartUtc < EndUtc)
    );

    CREATE TABLE station.Technician (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        StaffCode nvarchar(48) NOT NULL UNIQUE,
        DisplayName nvarchar(150) NOT NULL,
        IsActive bit NOT NULL DEFAULT 1,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL
    );

    CREATE TABLE station.TechnicianQualification (
        TechnicianId uniqueidentifier NOT NULL,
        QualificationCode nvarchar(48) NOT NULL,
        PRIMARY KEY (TechnicianId, QualificationCode),
        FOREIGN KEY (TechnicianId) REFERENCES station.Technician (Id)
    );

    CREATE TABLE station.BayStaffingBlock (
        BayId uniqueidentifier NOT NULL,
        SlotStartUtc datetime2(0) NOT NULL,
        TechnicianId uniqueidentifier NOT NULL,
        QualificationCode nvarchar(48) NOT NULL,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        PRIMARY KEY (BayId, SlotStartUtc),
        UNIQUE (TechnicianId, SlotStartUtc),
        UNIQUE (BayId, SlotStartUtc, TechnicianId),
        FOREIGN KEY (BayId) REFERENCES station.Bay (Id),
        FOREIGN KEY (TechnicianId, QualificationCode) REFERENCES station.TechnicianQualification (TechnicianId, QualificationCode),
        CHECK (DATEPART(minute, SlotStartUtc) % 15 = 0 AND DATEPART(second, SlotStartUtc) = 0)
    );

    CREATE TABLE booking.Booking (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        BookingNumber nvarchar(32) NOT NULL UNIQUE,
        CustomerAccountId uniqueidentifier NOT NULL,
        StationId uniqueidentifier NOT NULL,
        RequestedByPersonId uniqueidentifier NOT NULL,
        ServiceLocalDate date NOT NULL,
        RequestedStartUtc datetime2(0) NOT NULL,
        LatestFinishUtc datetime2(0) NOT NULL,
        Status nvarchar(16) NOT NULL,
        ReplacesBookingId uniqueidentifier NULL,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (CustomerAccountId) REFERENCES customer.CustomerAccount (Id),
        FOREIGN KEY (RequestedByPersonId) REFERENCES customer.Person (Id),
        FOREIGN KEY (StationId) REFERENCES station.Station (Id),
        UNIQUE (Id, CustomerAccountId),
        UNIQUE (Id, StationId),
        FOREIGN KEY (ReplacesBookingId, CustomerAccountId) REFERENCES booking.Booking (Id, CustomerAccountId),
        CHECK (ReplacesBookingId <> Id),
        CHECK (Status IN ('Confirmed','Cancelled','Replaced')),
        CHECK (RequestedStartUtc < LatestFinishUtc)
    );

    CREATE UNIQUE INDEX UX_Booking_Replacement ON booking.Booking (ReplacesBookingId) WHERE ReplacesBookingId IS NOT NULL;
    CREATE INDEX IX_Booking_AccountDate ON booking.Booking (CustomerAccountId, ServiceLocalDate);

    CREATE TABLE booking.BookingItem (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        BookingId uniqueidentifier NOT NULL UNIQUE,
        CustomerAccountId uniqueidentifier NOT NULL,
        AccountVehicleId uniqueidentifier NOT NULL,
        VehicleId uniqueidentifier NOT NULL,
        PriceVersionId uniqueidentifier NOT NULL,
        ServiceVersionId uniqueidentifier NOT NULL,
        ServiceNameSnapshot nvarchar(100) NOT NULL,
        ServiceStartedAtUtc datetime2(3) NULL,
        DurationMinutes smallint NOT NULL,
        Currency char(3) NOT NULL,
        UnitPriceSnapshot decimal(19,4) NOT NULL,
        TaxRateSnapshot decimal(9,6) NOT NULL,
        TaxAmountSnapshot decimal(19,4) NOT NULL,
        TotalSnapshot AS (UnitPriceSnapshot + TaxAmountSnapshot) PERSISTED,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (BookingId, CustomerAccountId) REFERENCES booking.Booking (Id, CustomerAccountId),
        FOREIGN KEY (AccountVehicleId, CustomerAccountId, VehicleId) REFERENCES customer.AccountVehicle (Id, CustomerAccountId, VehicleId),
        FOREIGN KEY (PriceVersionId, ServiceVersionId) REFERENCES catalog.PriceVersion (Id, ServiceVersionId),
        UNIQUE (Id, BookingId),
        UNIQUE (Id, BookingId, VehicleId),
        CHECK (DurationMinutes > 0 AND DurationMinutes % 15 = 0),
        CHECK (UnitPriceSnapshot >= 0 AND TaxAmountSnapshot >= 0 AND TaxRateSnapshot BETWEEN 0 AND 1)
    );

    CREATE TABLE booking.BayReservation (
        Id uniqueidentifier NOT NULL PRIMARY KEY,
        BookingItemId uniqueidentifier NOT NULL,
        BookingId uniqueidentifier NOT NULL,
        VehicleId uniqueidentifier NOT NULL,
        StationId uniqueidentifier NOT NULL,
        BayId uniqueidentifier NOT NULL,
        StartUtc datetime2(0) NOT NULL,
        EndUtc datetime2(0) NOT NULL,
        ReleasedAtUtc datetime2(3) NULL,
        ReplacesReservationId uniqueidentifier NULL,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        VersionStamp rowversion NOT NULL,
        FOREIGN KEY (BookingItemId, BookingId, VehicleId) REFERENCES booking.BookingItem (Id, BookingId, VehicleId),
        FOREIGN KEY (BookingId, StationId) REFERENCES booking.Booking (Id, StationId),
        FOREIGN KEY (BayId, StationId) REFERENCES station.Bay (Id, StationId),
        UNIQUE (Id, BookingItemId),
        FOREIGN KEY (ReplacesReservationId, BookingItemId) REFERENCES booking.BayReservation (Id, BookingItemId),
        UNIQUE (Id, BayId, VehicleId),
        CHECK (ReplacesReservationId <> Id),
        CHECK (StartUtc < EndUtc AND DATEPART(minute, StartUtc) % 15 = 0 AND DATEPART(second, StartUtc) = 0 AND DATEPART(minute, EndUtc) % 15 = 0 AND DATEPART(second, EndUtc) = 0)
    );

    CREATE UNIQUE INDEX UX_Reservation_ActiveItem ON booking.BayReservation (BookingItemId) WHERE ReleasedAtUtc IS NULL;

    CREATE TABLE booking.BayReservationSlot (
        ReservationId uniqueidentifier NOT NULL,
        BayId uniqueidentifier NOT NULL,
        VehicleId uniqueidentifier NOT NULL,
        TechnicianId uniqueidentifier NOT NULL,
        SlotStartUtc datetime2(0) NOT NULL,
        ReleasedAtUtc datetime2(3) NULL,
        PRIMARY KEY (ReservationId, SlotStartUtc),
        FOREIGN KEY (ReservationId, BayId, VehicleId) REFERENCES booking.BayReservation (Id, BayId, VehicleId),
        FOREIGN KEY (BayId, SlotStartUtc, TechnicianId) REFERENCES station.BayStaffingBlock (BayId, SlotStartUtc, TechnicianId)
    );

    CREATE UNIQUE INDEX UX_Slot_ActiveBay ON booking.BayReservationSlot (BayId, SlotStartUtc) WHERE ReleasedAtUtc IS NULL;

    CREATE UNIQUE INDEX UX_Slot_ActiveVehicle ON booking.BayReservationSlot (VehicleId, SlotStartUtc) WHERE ReleasedAtUtc IS NULL;

    CREATE UNIQUE INDEX UX_Slot_ActiveTechnician ON booking.BayReservationSlot (TechnicianId, SlotStartUtc) WHERE ReleasedAtUtc IS NULL;

    CREATE TABLE booking.BookingStatusHistory (
        Id bigint IDENTITY PRIMARY KEY,
        BookingId uniqueidentifier NOT NULL,
        BookingItemId uniqueidentifier NOT NULL,
        ToStatus nvarchar(16) NOT NULL,
        ChangedByPersonId uniqueidentifier NOT NULL,
        OccurredAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        Reason nvarchar(250) NULL,
        FOREIGN KEY (BookingItemId, BookingId) REFERENCES booking.BookingItem (Id, BookingId),
        FOREIGN KEY (ChangedByPersonId) REFERENCES customer.Person (Id),
        CHECK (ToStatus IN ('Confirmed','Cancelled','Replaced'))
    );

    CREATE INDEX IX_History_Booking ON booking.BookingStatusHistory (BookingId, OccurredAtUtc, Id);

    CREATE TABLE booking.BookingChange (
        Id bigint IDENTITY PRIMARY KEY,
        BookingId uniqueidentifier NOT NULL,
        BookingItemId uniqueidentifier NOT NULL,
        ChangeType nvarchar(20) NOT NULL,
        ChangedByPersonId uniqueidentifier NOT NULL,
        ApprovedByPersonId uniqueidentifier NULL,
        Reason nvarchar(250) NOT NULL,
        OldSnapshot nvarchar(max) NOT NULL,
        NewSnapshot nvarchar(max) NOT NULL,
        OccurredAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        FOREIGN KEY (BookingItemId, BookingId) REFERENCES booking.BookingItem (Id, BookingId),
        FOREIGN KEY (ChangedByPersonId) REFERENCES customer.Person (Id),
        FOREIGN KEY (ApprovedByPersonId) REFERENCES customer.Person (Id),
        CHECK (ChangeType IN ('Cancel','Reschedule','Replace','PriceAmendment')),
        CHECK (ChangeType <> 'PriceAmendment' OR ApprovedByPersonId IS NOT NULL),
        CHECK (ISJSON(OldSnapshot) = 1 AND ISJSON(NewSnapshot) = 1)
    );

    CREATE TABLE booking.RequestDeduplication (
        CustomerAccountId uniqueidentifier NOT NULL,
        Operation nvarchar(20) NOT NULL,
        IdempotencyKey nvarchar(128) COLLATE Latin1_General_100_BIN2 NOT NULL,
        PayloadHash binary(32) NOT NULL,
        ResultBookingId uniqueidentifier NOT NULL,
        ResultCode smallint NOT NULL,
        StoredResult nvarchar(max) NOT NULL,
        CreatedAtUtc datetime2(3) NOT NULL DEFAULT SYSUTCDATETIME(),
        ExpiresAtUtc datetime2(3) NOT NULL DEFAULT DATEADD(day, 90, SYSUTCDATETIME()),
        PRIMARY KEY (CustomerAccountId, Operation, IdempotencyKey),
        FOREIGN KEY (ResultBookingId, CustomerAccountId) REFERENCES booking.Booking (Id, CustomerAccountId),
        CHECK (Operation IN ('Create','Cancel','Reschedule') AND LEN(IdempotencyKey) > 0),
        CHECK (ResultCode BETWEEN 200 AND 299 AND ISJSON(StoredResult) = 1 AND CreatedAtUtc < ExpiresAtUtc)
    );

    INSERT dbo.AlphaSchemaMigration (Revision) VALUES (1);
    COMMIT;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK;
    THROW;
END CATCH;
