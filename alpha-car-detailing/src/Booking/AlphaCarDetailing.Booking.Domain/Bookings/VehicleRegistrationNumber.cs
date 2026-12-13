namespace AlphaCarDetailing.Booking.Domain.Bookings;

public sealed record VehicleRegistrationNumber
{
    public string Value { get; }

    public VehicleRegistrationNumber(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        Value = value.Trim().ToUpperInvariant();
        if (Value.Length > 20)
        {
            throw new ArgumentOutOfRangeException(nameof(value), "Maximum length is 20.");
        }
    }
}
