using System.Text.Json;
using Bogus;
using Spectre.Console;

if (!int.TryParse(Environment.GetEnvironmentVariable("ALPHA_SEED") ?? "101", out var seed))
{
    Console.Error.WriteLine("ALPHA_SEED must be an integer.");
    return 2;
}

var faker = new Faker("en") { Random = new Randomizer(seed) };
var customer = new { Id = "CUSTOMER-01", Name = faker.Name.FullName() };
var vehicle = new { Id = "VEHICLE-01", CustomerId = customer.Id, Registration = "LEA-1234" };
var station = new { Id = "STATION-01", Name = "Alpha Central", BayId = "BAY-01" };
var service = new { Id = "SERVICE-01", Name = "Exterior wash", DurationMinutes = 30 };
var staffing = new
{
    Id = "STAFF-01", Name = faker.Name.FullName(), StationId = station.Id,
    station.BayId, ServiceId = service.Id, ShiftStartUtc = "2030-01-15T08:00:00Z",
    ShiftEndUtc = "2030-01-15T16:00:00Z"
};
var fixtures = new { customer, vehicle, station, service, staffing };
AnsiConsole.Create(new AnsiConsoleSettings { Out = new AnsiConsoleOutput(Console.Error) })
    .MarkupLine("[green]UC-01.01 fixture preview[/] (JSON on stdout)");
Console.WriteLine(JsonSerializer.Serialize(fixtures, new JsonSerializerOptions { WriteIndented = true }));
return 0;
