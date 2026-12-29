using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Bogus;

namespace SeedGenerator;

internal sealed class DataGenerator
{
    private static string Id(string key)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes("alpha/retail/v1/" + key));
        return new Guid(hash.AsSpan(0, 16)).ToString();
    }

    public Fixtures Generate(DateOnly date, int seed, int count = 2, int startNumber = 1)
    {
        if (count < 1 || startNumber < 1 || (long)startNumber + count - 1 > int.MaxValue)
            throw new ArgumentException("Use positive customer numbers and a range within Int32.");

        var fixtures = new Fixtures();
        var faker = new Faker("en") { Random = new Randomizer(seed) };
        // Preserve the original two customer names and five technicians for existing databases.
        var initialNames = new[] { faker.Name.FullName(), faker.Name.FullName() };
        var car = Id("car");
        var service = Id("wash");
        var version = Id("wash/v1");
        var station = Id("central");
        const string since = "20200101";
        fixtures.Add("catalog.VehicleType", "Id Code", car, "CAR");
        for (int offset = 0; offset < count; offset++)
        {
            int i = startNumber + offset;
            var name = i <= initialNames.Length
                ? initialNames[i - 1]
                : new Faker("en") { Random = new Randomizer(unchecked(seed + i)) }.Name.FullName();
            var registration = i switch
            {
                1 => "LEA-1234",
                2 => "LEA-5678",
                _ => $"ALPHA-{i:000000}"
            };
            var person = Id($"person/{i}");
            var account = Id($"account/{i}");
            var vehicle = Id($"vehicle/{i}");
            fixtures.Add("customer.Person", "Id FullName LocalActorKey", person, name, $"dev-customer-{i:00}");
            fixtures.Add("customer.CustomerAccount", "Id AccountNumber PrimaryPersonId DisplayName BillingCurrency",
                account, $"CUSTOMER-{i:00}", person, name, "PKR");
            fixtures.Add("customer.Vehicle", "Id RegistrationNumber RegistrationJurisdiction VehicleTypeId",
                vehicle, registration, "PK-PB", car);
            fixtures.Add("customer.AccountVehicle", "Id CustomerAccountId VehicleId ValidFrom",
                Id($"link/{i}"), account, vehicle, since);
        }
        fixtures.Add("catalog.Service", "Id ServiceCode Name", service, "SERVICE-01", "Exterior wash");
        fixtures.Add("catalog.ServiceVersion", "Id ServiceId VersionNumber DurationMinutes RequiredBayType QualificationCode ValidFrom",
            version, service, "1", "30", "Standard", "WASH", since);
        fixtures.Add("catalog.ServiceVehicleType", "ServiceVersionId VehicleTypeId", version, car);
        fixtures.Add("catalog.PriceVersion", "Id ServiceVersionId VehicleTypeId Currency UnitPrice TaxRate ValidFrom",
            Id("rate"), version, car, "PKR", "800.0000", "0.000000", since);
        fixtures.Add("station.Station", "Id StationCode Name TimeZoneId", station, "STATION-01", "Alpha Central", "Pakistan Standard Time");
        fixtures.Add("station.StationService", "StationId ServiceId ValidFrom", station, service, since);
        fixtures.Add("station.StationVehicleType", "StationId VehicleTypeId", station, car);
        for (int day = 1; day <= 7; day++)
            fixtures.Add("station.OpeningHours", "StationId IsoWeekday LocalOpen LocalClose ValidFrom",
                station, day.ToString(CultureInfo.InvariantCulture), "09:00:00", "18:00:00", since);

        for (int i = 1; i <= 5; i++)
        {
            var bay = Id($"bay/{i}");
            var staff = Id($"staff/{i}");
            fixtures.Add("station.Bay", "Id StationId BayCode BayType", bay, station, $"BAY-{i:00}", i == 5 ? "Detailing" : "Standard");
            fixtures.Add("station.Technician", "Id StaffCode DisplayName", staff, $"STAFF-{i:00}", faker.Name.FullName());
            fixtures.Add("station.TechnicianQualification", "TechnicianId QualificationCode", staff, "WASH");
            for (int minute = 0; minute < 60; minute += 15)
            {
                var start = date.ToDateTime(new TimeOnly(8, minute));
                fixtures.Add("station.BayStaffingBlock", "BayId SlotStartUtc TechnicianId QualificationCode",
                    bay, start.ToString("yyyy-MM-ddTHH:mm:ss", CultureInfo.InvariantCulture), staff, "WASH");
            }
        }

        return fixtures;
    }
}
