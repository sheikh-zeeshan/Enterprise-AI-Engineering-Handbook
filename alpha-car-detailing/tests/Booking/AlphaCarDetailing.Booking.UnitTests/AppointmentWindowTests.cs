using AlphaCarDetailing.Booking.Domain.Bookings;
using Xunit;

namespace AlphaCarDetailing.Booking.UnitTests;

public class AppointmentWindowTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 15, 18, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Enforces_local_horizon_lead_and_exact_quarter_hours()
    {
        var zone = TimeZoneInfo.FindSystemTimeZoneById("Pakistan Standard Time");
        Assert.True(AppointmentWindow.Eligible(Now, Now.AddHours(1), zone));
        Assert.False(AppointmentWindow.Eligible(Now, Now.AddMinutes(45), zone));
        Assert.False(AppointmentWindow.Eligible(Now, Now.AddHours(1).AddTicks(1), zone));
        Assert.True(AppointmentWindow.Eligible(Now, Now.AddDays(30), zone));
        Assert.False(AppointmentWindow.Eligible(Now, Now.AddDays(30).AddHours(1), zone));
    }

    [Fact]
    public void Requires_one_contiguous_bay_and_prefers_standard_over_detailing()
    {
        var standard = Guid.NewGuid();
        var detailing = Guid.NewGuid();
        StaffedSlot[] slots =
        [
            new(standard, "B", "Standard", Now),
            new(standard, "B", "Standard", Now.AddMinutes(30)),
            new(detailing, "A", "Detailing", Now),
            new(detailing, "A", "Detailing", Now.AddMinutes(15))
        ];
        Assert.Equal(detailing, Assert.Single(AppointmentWindow.Find(slots, 30, "Standard")).BayId);
        Assert.Empty(AppointmentWindow.Find(slots.Take(2), 30, "Detailing"));
        var filled = slots.Append(new(standard, "B", "Standard", Now.AddMinutes(15)));
        Assert.Equal(standard, AppointmentWindow.Find(filled, 30, "Standard").First().BayId);
    }
}
