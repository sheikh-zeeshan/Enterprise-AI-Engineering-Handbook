-- Only published, completely staffed quarter hours on the requested local day qualify.
SELECT b.Id, b.BayCode, b.BayType, block.SlotStartUtc
FROM station.Bay b WITH (HOLDLOCK)
JOIN station.BayStaffingBlock block WITH (HOLDLOCK) ON block.BayId=b.Id
JOIN station.Technician tech WITH (HOLDLOCK) ON tech.Id=block.TechnicianId
CROSS APPLY (SELECT block.SlotStartUtc AT TIME ZONE 'UTC' AT TIME ZONE @zone,
    DATEADD(minute,15,block.SlotStartUtc)) times(localStart, finishUtc)
CROSS APPLY (SELECT times.finishUtc AT TIME ZONE 'UTC' AT TIME ZONE @zone) ending(localEnd)
WHERE b.StationId=@station AND b.IsActive=1 AND tech.IsActive=1
    AND block.QualificationCode=@qualification
    AND block.SlotStartUtc>=@start AND block.SlotStartUtc<DATEADD(hour, 26, @start)
    AND CONVERT(date,times.localStart)=@day AND CONVERT(date,ending.localEnd)=@day
    AND EXISTS (
        SELECT 1 FROM station.OpeningHours hours WITH (HOLDLOCK)
        WHERE hours.StationId=@station AND hours.IsoWeekday=@weekday
            AND hours.ValidFrom<=@day AND (hours.ValidTo IS NULL OR @day<hours.ValidTo)
            AND hours.LocalOpen<=CONVERT(time,times.localStart)
            AND hours.LocalClose>=CONVERT(time,ending.localEnd))
    AND NOT EXISTS (
        SELECT 1 FROM station.Closure c WITH (HOLDLOCK)
        WHERE c.StationId=@station AND c.IsActive=1 AND (c.BayId IS NULL OR c.BayId=b.Id)
            AND c.StartUtc<times.finishUtc AND c.EndUtc>block.SlotStartUtc)
    AND NOT EXISTS (
        SELECT 1 FROM booking.BayReservationSlot used
        WHERE used.SlotStartUtc=block.SlotStartUtc AND used.ReleasedAtUtc IS NULL
            AND (used.BayId=b.Id OR used.VehicleId=@vehicle OR used.TechnicianId=tech.Id));
