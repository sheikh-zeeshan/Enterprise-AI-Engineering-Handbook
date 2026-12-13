using AlphaCarDetailing.Booking.Domain.Bookings;
using Xunit;

namespace AlphaCarDetailing.Booking.UnitTests;

public class VehicleRegistrationTests
{
    [Fact]
    public void Normalizes_registration_for_comparison() =>
        Assert.Equal("LEA-1234", new VehicleRegistrationNumber(" lea-1234 ").Value);

    [Theory]
    [InlineData(" ")]
    [InlineData("123456789012345678901")]
    public void Rejects_invalid_registrations(string input) =>
        Assert.ThrowsAny<ArgumentException>(() => new VehicleRegistrationNumber(input));
}
