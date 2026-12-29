using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AlphaCarDetailing.Booking.ComponentTests;

public sealed class LocalSqlFactAttribute : FactAttribute
{
    public LocalSqlFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("BOOKING_TEST_SQL")))
            Skip = "Run scripts/verify-booking.ps1 with LocalDB.";
    }
}

public sealed class CreateBookingTests
{
    private static readonly string ConnectionString = Environment.GetEnvironmentVariable("BOOKING_TEST_SQL") ?? "";
    private static readonly DateTimeOffset Fixture = new(2030, 1, 15, 8, 0, 0, TimeSpan.Zero);
    private static readonly Guid Station = FixtureId("central");
    private static readonly Guid Service = FixtureId("wash");

    private static Guid FixtureId(string key)
    {
        var bytes = System.Text.Encoding.UTF8.GetBytes("alpha/retail/v1/" + key);
        return new Guid(System.Security.Cryptography.SHA256.HashData(bytes).AsSpan(0, 16));
    }

    private sealed class FixedClock : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => Fixture.AddHours(-2);
    }

    private sealed class Host(int customer, string environment = "Development") : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Booking:Actor", $"dev-customer-{customer:00}");
            builder.UseSetting("ALPHA_SQL_CONNECTION", ConnectionString);
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(new FixedClock()));
        }
    }

    private static async Task<int> Sql(string statement)
    {
        var target = new SqlConnectionStringBuilder(ConnectionString);
        Assert.Matches("^BookingProof[a-f0-9]{32}$", target.InitialCatalog);
        Assert.Equal(@"(localdb)\" + target.InitialCatalog, target.DataSource);
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        using var command = new SqlCommand(statement, connection);
        return Convert.ToInt32(await command.ExecuteScalarAsync());
    }

    private static async Task<DateTimeOffset> StaffDay(int offset)
    {
        await Sql($"""
            INSERT station.BayStaffingBlock (BayId, SlotStartUtc, TechnicianId, QualificationCode)
            SELECT BayId, DATEADD(day,{offset},SlotStartUtc), TechnicianId, QualificationCode
            FROM station.BayStaffingBlock WHERE SlotStartUtc>='20300115' AND SlotStartUtc<'20300116'
            """);
        return Fixture.AddDays(offset);
    }

    private static object Body(int customer, DateTimeOffset start, Guid? station = null) =>
        new { vehicleId = FixtureId($"vehicle/{customer}"), stationId = station ?? Station, serviceId = Service, startUtc = start };

    private static async Task<(int Status, string Body)> Post(HttpClient client, object payload, string? key)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/bookings");
        if (key != null)
            request.Headers.Add("Idempotency-Key", key);
        request.Content = JsonContent.Create(payload);
        using var response = await client.SendAsync(request);
        return ((int)response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static async Task<int> Writes() => await Sql("""
        SELECT (SELECT COUNT(*) FROM booking.Booking) + (SELECT COUNT(*) FROM booking.BookingItem)
            + (SELECT COUNT(*) FROM booking.BayReservation) + (SELECT COUNT(*) FROM booking.BayReservationSlot)
            + (SELECT COUNT(*) FROM booking.BookingStatusHistory) + (SELECT COUNT(*) FROM booking.RequestDeduplication)
        """);

    [LocalSqlFact]
    public async Task Confirmation_persists_the_quote_and_two_consecutive_staffed_slots()
    {
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        var response = await Post(client, Body(1, Fixture), "first");
        Assert.True(response.Status == 201, response.Body);
        using var json = JsonDocument.Parse(response.Body);
        var result = json.RootElement;
        Assert.Equal(Fixture.AddMinutes(30), result.GetProperty("endUtc").GetDateTimeOffset());
        Assert.Equal(800m, result.GetProperty("total").GetDecimal());
        Assert.Equal("PKR", result.GetProperty("currency").GetString());
        var id = result.GetProperty("bookingId").GetGuid();
        Assert.Equal(before + 7, await Writes());
        Assert.Equal(2, await Sql($"""
            SELECT COUNT(*) FROM booking.Booking h
            JOIN booking.BookingItem i ON i.BookingId=h.Id
            JOIN booking.BayReservation r ON r.BookingItemId=i.Id
            JOIN booking.BayReservationSlot s ON s.ReservationId=r.Id
            JOIN booking.BookingStatusHistory events ON events.BookingItemId=i.Id
            JOIN booking.RequestDeduplication d ON d.ResultBookingId=h.Id
            JOIN station.Bay b ON b.Id=r.BayId
            WHERE h.Id='{id}' AND h.Status='Confirmed' AND events.ToStatus='Confirmed'
              AND h.BookingNumber='{Guid.ParseExact(result.GetProperty("bookingNumber").GetString()!, "N"):N}'
              AND i.TotalSnapshot=800 AND i.DurationMinutes=30 AND i.Currency='PKR'
              AND r.StartUtc='2030-01-15T08:00:00' AND r.EndUtc='2030-01-15T08:30:00'
              AND s.SlotStartUtc IN ('2030-01-15T08:00:00','2030-01-15T08:15:00')
              AND b.BayType='Standard' AND s.ReleasedAtUtc IS NULL
            """));
    }

    [LocalSqlFact]
    public async Task Invalid_requests_and_identity_overrides_leave_no_rows()
    {
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        Assert.Equal(400, (await Post(client, Body(1, Fixture), null)).Status);
        Assert.Equal(400, (await Post(client, new { vehicleIds = new[] { 1, 2 } }, "multi")).Status);
        Assert.Equal(400, (await Post(client, new { actor = "dev-customer-02" }, "spoof")).Status);
        Assert.Equal(400, (await Post(client, new
        {
            vehicleId = FixtureId("vehicle/1"),
            stationId = Station,
            serviceId = Service,
            startUtc = Fixture,
            customerAccountId = FixtureId("account/2")
        }, "override")).Status);
        Assert.Equal(400, (await Post(client, Body(1, Fixture), new string('k', 129))).Status);
        Assert.Equal(422, (await Post(client, Body(2, Fixture), "owner")).Status);
        Assert.Equal(422, (await Post(client, Body(1, Fixture.AddDays(-1)), "past")).Status);
        Assert.Equal(422, (await Post(client, Body(1, Fixture.AddDays(31)), "future")).Status);
        Assert.Equal(422, (await Post(client, Body(1, Fixture.AddMinutes(1)), "off-grid")).Status);
        using var unknown = new Host(99);
        using var unauthorized = unknown.CreateClient();
        Assert.Equal(401, (await Post(unauthorized, Body(1, Fixture), "invalid")).Status);
        using var production = new Host(1, "Production");
        using var disabled = production.CreateClient();
        Assert.Equal(404, (await Post(disabled, Body(1, Fixture), "disabled")).Status);
        Assert.Equal(before, await Writes());
    }

    [LocalSqlFact]
    public async Task Concurrent_and_sequential_retries_use_the_stored_response()
    {
        var start = await StaffDay(1);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        var body = Body(1, start);
        var attempts = await Task.WhenAll(Enumerable.Range(0, 6).Select(_ => Post(client, body, "shared")));
        Assert.All(attempts, result => Assert.Equal(201, result.Status));
        var original = Assert.Single(attempts.Distinct());
        Assert.Equal(original, await Post(client, body, "shared"));
        Assert.Equal(409, (await Post(client, Body(1, start.AddMinutes(30)), "shared")).Status);
        Assert.Equal(original, await Post(client, body, "shared"));
        Assert.Equal(before + 7, await Writes());

        using var other = new Host(2);
        using var second = other.CreateClient();
        Assert.Equal(201, (await Post(second, Body(2, start), "shared")).Status);
        Assert.Equal(before + 14, await Writes());
    }

    [LocalSqlFact]
    public async Task A_failure_at_the_last_insert_rolls_back_and_allows_retry()
    {
        var start = await StaffDay(2);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        await Sql("""
            CREATE TRIGGER booking.FailReplayInsert ON booking.RequestDeduplication AFTER INSERT AS
            BEGIN
                THROW 51080, 'Injected failure', 1;
            END
            """);
        try
        {
            Assert.Equal(503, (await Post(client, Body(1, start), "rollback")).Status);
            Assert.Equal(before, await Writes());
        }
        finally
        {
            await Sql("DROP TRIGGER booking.FailReplayInsert");
        }
        Assert.Equal(201, (await Post(client, Body(1, start), "rollback")).Status);
        Assert.Equal(before + 7, await Writes());
    }

    [LocalSqlFact]
    public async Task Five_bays_accept_only_five_of_six_independent_requests()
    {
        var start = await StaffDay(3);
        var before = await Writes();
        async Task<int> Compete(int customer)
        {
            using var host = new Host(customer);
            using var client = host.CreateClient();
            return (await Post(client, Body(customer, start), $"five-{customer}")).Status;
        }
        var statuses = await Task.WhenAll(Enumerable.Range(1, 6).Select(Compete));
        Assert.Equal(new[] { 201, 201, 201, 201, 201, 409 }, statuses.Order().ToArray());
        Assert.Equal(before + 35, await Writes());
        Assert.Equal(5, await Sql("""
            SELECT COUNT(DISTINCT BayId) FROM booking.BayReservationSlot
            WHERE ReleasedAtUtc IS NULL AND SlotStartUtc='20300118 08:00'
            """));
    }

    [LocalSqlFact]
    public async Task One_remaining_bay_produces_one_winner_and_a_later_option()
    {
        var start = await StaffDay(4);
        await Sql("""
            INSERT station.Closure (Id, StationId, BayId, StartUtc, EndUtc, Reason)
            SELECT NEWID(),StationId,Id,'20300119 08:15','20300119 08:30','Maintenance'
            FROM station.Bay WHERE BayCode<>'BAY-01'
            """);
        using var host = new Host(1);
        using var other = new Host(2);
        using var first = host.CreateClient();
        using var second = other.CreateClient();
        var before = await Writes();
        var results = await Task.WhenAll(Post(first, Body(1, start), "last"), Post(second, Body(2, start), "last"));
        Assert.Single(results, result => result.Status == 201);
        var loser = Assert.Single(results, result => result.Status == 409);
        using var json = JsonDocument.Parse(loser.Body);
        Assert.Equal(start.AddMinutes(30), json.RootElement.GetProperty("alternatives")[0].GetDateTimeOffset());
        Assert.Equal(before + 7, await Writes());
    }

    [LocalSqlFact]
    public async Task Closed_station_missing_qualification_and_gapped_capacity_do_not_confirm()
    {
        var start = await StaffDay(5);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        await Sql($"""
            INSERT station.Closure (Id, StationId, StartUtc, EndUtc, Reason)
            VALUES (NEWID(),'{Station}','20300120 08:15','20300120 08:30','Holiday')
            """);
        Assert.Equal(409, (await Post(client, Body(1, start), "holiday")).Status);
        Assert.Equal(409, (await Post(client, Body(1, start.AddHours(6)), "after-hours")).Status);
        Assert.Equal(409, (await Post(client, Body(1, start.AddMinutes(45)), "missing-end")).Status);
        await Sql("UPDATE station.Technician SET IsActive=0");
        try
        {
            Assert.Equal(409, (await Post(client, Body(1, start.AddMinutes(30)), "no-staff")).Status);
        }
        finally
        {
            await Sql("UPDATE station.Technician SET IsActive=1");
        }
        await Sql("UPDATE catalog.ServiceVersion SET QualificationCode='SPECIAL'");
        try
        {
            Assert.Equal(409, (await Post(client, Body(1, start.AddMinutes(30)), "skills")).Status);
        }
        finally
        {
            await Sql("UPDATE catalog.ServiceVersion SET QualificationCode='WASH'");
        }
        await Sql("UPDATE catalog.Service SET IsActive=0");
        try
        {
            Assert.Equal(422, (await Post(client, Body(1, start), "service")).Status);
        }
        finally
        {
            await Sql("UPDATE catalog.Service SET IsActive=1");
        }
        Assert.Equal(before, await Writes());
    }

    [LocalSqlFact]
    public async Task One_vehicle_cannot_overlap_at_two_stations_even_with_distinct_staff()
    {
        var start = await StaffDay(6);
        var remote = Guid.NewGuid();
        await Sql($"""
            DECLARE @remote uniqueidentifier='{remote}', @bay uniqueidentifier=NEWID(), @tech uniqueidentifier=NEWID();
            INSERT station.Station (Id,StationCode,Name,TimeZoneId)
                SELECT @remote,'REMOTE','Second station',TimeZoneId FROM station.Station WHERE Id='{Station}';
            INSERT station.StationService (StationId,ServiceId,ValidFrom)
                SELECT @remote,ServiceId,ValidFrom FROM station.StationService WHERE StationId='{Station}';
            INSERT station.StationVehicleType (StationId,VehicleTypeId)
                SELECT @remote,VehicleTypeId FROM station.StationVehicleType WHERE StationId='{Station}';
            INSERT station.OpeningHours (StationId,IsoWeekday,LocalOpen,LocalClose,ValidFrom)
                SELECT @remote,IsoWeekday,LocalOpen,LocalClose,ValidFrom
                FROM station.OpeningHours WHERE StationId='{Station}';
            INSERT station.Bay (Id,StationId,BayCode,BayType) VALUES (@bay,@remote,'REMOTE','Standard');
            INSERT station.Technician (Id,StaffCode,DisplayName) VALUES (@tech,'REMOTE','Independent technician');
            INSERT station.TechnicianQualification (TechnicianId,QualificationCode) VALUES (@tech,'WASH');
            INSERT station.BayStaffingBlock (BayId, SlotStartUtc, TechnicianId, QualificationCode)
                SELECT DISTINCT @bay, SlotStartUtc, @tech, QualificationCode FROM station.BayStaffingBlock
                WHERE SlotStartUtc>='20300121' AND SlotStartUtc<'20300122';
            """);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var before = await Writes();
        var attempts = await Task.WhenAll(Post(client, Body(1, start), "central"),
            Post(client, Body(1, start.AddMinutes(15), remote), "remote"));
        Assert.Single(attempts, result => result.Status == 201);
        Assert.Single(attempts, result => result.Status == 409);
        Assert.Equal(before + 7, await Writes());

        // The remote bay is usable after either race outcome.
        var otherStation = attempts[0].Status == 201 ? remote : Station;
        using var another = new Host(2);
        using var other = another.CreateClient();
        Assert.Equal(201, (await Post(other, Body(2, start, otherStation), "control")).Status);
    }

    private static async Task<JsonElement> View(HttpClient client, Guid id)
    {
        using var response = await client.GetAsync($"/api/bookings/{id}");
        Assert.Equal(200, (int)response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<Guid> Create(HttpClient client, DateTimeOffset start, string key)
    {
        var response = await Post(client, Body(1, start), key);
        Assert.True(response.Status == 201, response.Body);
        using var json = JsonDocument.Parse(response.Body);
        return json.RootElement.GetProperty("bookingId").GetGuid();
    }

    [LocalSqlFact]
    public async Task View_uses_the_snapshot_is_read_only_and_hides_other_accounts()
    {
        var start = await StaffDay(7);
        using var host = new Host(1);
        using var client = host.CreateClient();
        using var stranger = new Host(2);
        using var other = stranger.CreateClient();
        var id = await Create(client, start, "view");
        await Sql("UPDATE catalog.PriceVersion SET UnitPrice=999");
        try
        {
            var before = await Writes();
            var stamp = await Sql("SELECT CONVERT(int,@@DBTS)");
            var detail = await View(client, id);
            Assert.Equal(id, detail.GetProperty("bookingId").GetGuid());
            Assert.Equal("Confirmed", detail.GetProperty("status").GetString());
            Assert.Equal(Station, detail.GetProperty("stationId").GetGuid());
            var item = Assert.Single(detail.GetProperty("items").EnumerateArray());
            Assert.Equal(FixtureId("vehicle/1"), item.GetProperty("vehicleId").GetGuid());
            Assert.Equal(800m, item.GetProperty("unitPrice").GetDecimal());
            Assert.Equal(800m, detail.GetProperty("total").GetDecimal());
            var reservation = Assert.Single(item.GetProperty("reservations").EnumerateArray());
            Assert.Equal(start, reservation.GetProperty("startUtc").GetDateTimeOffset());
            Assert.Equal(start.AddMinutes(30), reservation.GetProperty("endUtc").GetDateTimeOffset());
            Assert.Single(detail.GetProperty("history").EnumerateArray());
            Assert.Equal(detail.GetRawText(), (await View(client, id)).GetRawText());

            using var missing = await other.GetAsync($"/api/bookings/{Guid.NewGuid()}");
            using var denied = await other.GetAsync($"/api/bookings/{id}");
            Assert.Equal(404, (int)denied.StatusCode);
            Assert.Equal(missing.StatusCode, denied.StatusCode);
            Assert.Equal(await missing.Content.ReadAsStringAsync(), await denied.Content.ReadAsStringAsync());
            Assert.Equal(before, await Writes());
            Assert.Equal(stamp, await Sql("SELECT CONVERT(int,@@DBTS)"));
        }
        finally
        {
            await Sql("UPDATE catalog.PriceVersion SET UnitPrice=800");
        }
    }
}
