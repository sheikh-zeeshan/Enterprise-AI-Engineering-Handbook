namespace AlphaCarDetailing.Booking.Domain.Bookings;

public enum ChangePermission { Customer, StaffRequired, Staff, Started }

public static class ChangePolicy
{
    public static ChangePermission Check(DateTimeOffset now, DateTimeOffset start, bool started, bool stationStaff)
    {
        if (started || now >= start)
            return ChangePermission.Started;
        if (stationStaff)
            return ChangePermission.Staff;
        return start - now >= TimeSpan.FromHours(2) ? ChangePermission.Customer : ChangePermission.StaffRequired;
    }
}
