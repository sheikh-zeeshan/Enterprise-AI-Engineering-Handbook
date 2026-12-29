namespace AlphaCarDetailing.Booking.Domain.Bookings;

public record StaffedSlot(Guid BayId, string BayCode, string BayType, DateTimeOffset StartUtc);

public sealed record AppointmentWindow(DateTimeOffset StartUtc, DateTimeOffset EndUtc, Guid BayId)
{
    public static bool Eligible(DateTimeOffset now, DateTimeOffset requested, TimeZoneInfo zone)
    {
        var today = TimeZoneInfo.ConvertTime(now, zone).Date;
        var day = TimeZoneInfo.ConvertTime(requested, zone).Date;
        return requested.Offset == TimeSpan.Zero && requested.Ticks % TimeSpan.FromMinutes(15).Ticks == 0
            && requested >= now.AddHours(1) && day >= today && day <= today.AddDays(30);
    }

    public static IEnumerable<AppointmentWindow> Find(IEnumerable<StaffedSlot> slots, int minutes, string requiredType)
    {
        if (minutes <= 0 || minutes % 15 != 0)
            throw new ArgumentOutOfRangeException(nameof(minutes));

        var compatible = slots.Where(s => s.BayType == requiredType ||
            (requiredType == "Standard" && s.BayType == "Detailing")).ToArray();
        var free = compatible.Select(s => (s.BayId, s.StartUtc)).ToHashSet();
        foreach (var slot in compatible.OrderBy(s => s.StartUtc)
            .ThenBy(s => s.BayType != requiredType).ThenBy(s => s.BayCode, StringComparer.Ordinal))
        {
            var end = slot.StartUtc.AddMinutes(minutes);
            var cursor = slot.StartUtc;
            while (cursor < end && free.Contains((slot.BayId, cursor)))
                cursor = cursor.AddMinutes(15);
            if (cursor == end)
                yield return new(slot.StartUtc, end, slot.BayId);
        }
    }
}
