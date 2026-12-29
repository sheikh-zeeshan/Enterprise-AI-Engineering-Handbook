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

    private sealed class FixedClock(DateTimeOffset? now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now ?? Fixture.AddHours(-2);
    }

    private sealed class Host(int customer, string environment = "Development", DateTimeOffset? now = null,
        Guid? staffStation = null) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Booking:Actor", $"dev-customer-{customer:00}");
            builder.UseSetting("ALPHA_SQL_CONNECTION", ConnectionString);
            if (staffStation != null)
            {
                builder.UseSetting("Booking:StaffActor", $"dev-customer-{customer:00}");
                builder.UseSetting("Booking:StaffStationId", staffStation.Value.ToString());
            }
            builder.ConfigureServices(services => services.AddSingleton<TimeProvider>(new FixedClock(now)));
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

    private static async Task<(int Status, string Body)> Post(HttpClient client, object payload, string? key,
        string path = "/api/bookings")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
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
        var remote = await OtherStation(6);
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

    private static async Task<Guid> OtherStation(int offset)
    {
        var remote = Guid.NewGuid();
        await Sql($"""
            DECLARE @remote uniqueidentifier='{remote}', @bay uniqueidentifier=NEWID(), @tech uniqueidentifier=NEWID();
            INSERT station.Station (Id,StationCode,Name,TimeZoneId)
                SELECT @remote,'REMOTE-{offset}','Second station',TimeZoneId FROM station.Station WHERE Id='{Station}';
            INSERT station.StationService (StationId,ServiceId,ValidFrom)
                SELECT @remote,ServiceId,ValidFrom FROM station.StationService WHERE StationId='{Station}';
            INSERT station.StationVehicleType (StationId,VehicleTypeId)
                SELECT @remote,VehicleTypeId FROM station.StationVehicleType WHERE StationId='{Station}';
            INSERT station.OpeningHours (StationId,IsoWeekday,LocalOpen,LocalClose,ValidFrom)
                SELECT @remote,IsoWeekday,LocalOpen,LocalClose,ValidFrom
                FROM station.OpeningHours WHERE StationId='{Station}';
            INSERT station.Bay (Id,StationId,BayCode,BayType) VALUES (@bay,@remote,'REMOTE-{offset}','Standard');
            INSERT station.Technician (Id,StaffCode,DisplayName) VALUES (@tech,'REMOTE-{offset}','Independent technician');
            INSERT station.TechnicianQualification (TechnicianId,QualificationCode) VALUES (@tech,'WASH');
            INSERT station.BayStaffingBlock (BayId, SlotStartUtc, TechnicianId, QualificationCode)
                SELECT DISTINCT @bay, SlotStartUtc, @tech, QualificationCode FROM station.BayStaffingBlock
                WHERE SlotStartUtc>=DATEADD(day,{offset},CONVERT(datetime2,'20300115'))
                  AND SlotStartUtc<DATEADD(day,{offset}+1,CONVERT(datetime2,'20300115'));
            """);
        return remote;
    }

    private sealed record Target(Guid Booking, Guid Item, Guid Reservation)
    {
        public string Path => $"/api/bookings/{Booking}/items/{Item}";
    }

    private static async Task<Target> Active(HttpClient client, Guid id)
    {
        var detail = await View(client, id);
        var item = detail.GetProperty("items")[0];
        var active = Assert.Single(item.GetProperty("reservations").EnumerateArray(),
            block => !block.TryGetProperty("releasedAtUtc", out _));
        return new(id, item.GetProperty("itemId").GetGuid(), active.GetProperty("reservationId").GetGuid());
    }

    private static Task<(int Status, string Body)> Cancel(HttpClient client, Target source, string key,
        string reason = "Changed plans") =>
        Post(client, new { reservationId = source.Reservation, reason }, key, source.Path + "/cancellations");

    private static Task<(int Status, string Body)> Move(HttpClient client, Target source, string key,
        DateTimeOffset start, Guid? station = null, object? approval = null) =>
        Post(client, new
        {
            reservationId = source.Reservation,
            reason = "New schedule",
            stationId = station ?? Station,
            startUtc = start,
            approval
        }, key, source.Path + "/reschedules");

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

    [LocalSqlFact]
    public async Task Exact_cutoff_releases_once_and_the_capacity_is_reusable()
    {
        var start = await StaffDay(8);
        using var host = new Host(1, now: start.AddHours(-2));
        using var client = host.CreateClient();
        var id = await Create(client, start, "exact");
        var source = await Active(client, id);
        var response = await Cancel(client, source, "exact");
        Assert.True(response.Status == 200, response.Body);
        using var json = JsonDocument.Parse(response.Body);
        Assert.Equal(0m, json.RootElement.GetProperty("fee").GetDecimal());
        Assert.Equal(response, await Cancel(client, source, "exact"));
        Assert.Equal(409, (await Cancel(client, source, "exact", "different")).Status);
        Assert.Equal(409, (await Cancel(client, source, "another-key")).Status);
        var cancelled = await View(client, id);
        Assert.Equal("Cancelled", cancelled.GetProperty("status").GetString());
        Assert.Equal(new[] { "Confirmed", "Cancelled" }, cancelled.GetProperty("history").EnumerateArray()
            .Select(e => e.GetProperty("status").GetString()).ToArray());
        Assert.Single(cancelled.GetProperty("changes").EnumerateArray());
        Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NOT NULL"));
        var reuse = await Create(client, start, "reuse");
        Assert.NotEqual(id, reuse);
    }

    [LocalSqlFact]
    public async Task Late_changes_require_scoped_staff_and_no_changes_after_service_start()
    {
        var start = await StaffDay(9);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "late");
        var source = await Active(client, id);
        var late = start.AddHours(-2).AddSeconds(1);
        using var lateHost = new Host(1, now: late);
        using var customer = lateHost.CreateClient();
        Assert.Equal(403, (await Cancel(customer, source, "late-self")).Status);
        Assert.Equal(403, (await Move(customer, source, "late-move", start.AddMinutes(15))).Status);
        using var strangerHost = new Host(2);
        using var stranger = strangerHost.CreateClient();
        Assert.Equal(404, (await Cancel(stranger, source, "wrong-owner")).Status);
        Assert.Equal(404, (await Move(stranger, source, "foreign", start.AddMinutes(15))).Status);
        using var wrongStation = new Host(2, now: late, staffStation: Guid.NewGuid());
        using var wrong = wrongStation.CreateClient();
        Assert.Equal(404, (await Cancel(wrong, source, "wrong-desk")).Status);
        using var deskHost = new Host(2, now: late, staffStation: Station);
        using var desk = deskHost.CreateClient();
        await Sql($"UPDATE booking.BookingItem SET ServiceStartedAtUtc=SYSUTCDATETIME() WHERE Id='{source.Item}'");
        Assert.Equal(409, (await Cancel(desk, source, "started")).Status);
        await Sql($"UPDATE booking.BookingItem SET ServiceStartedAtUtc=NULL WHERE Id='{source.Item}'");
        using var atStart = new Host(2, now: start, staffStation: Station);
        using var tooLate = atStart.CreateClient();
        Assert.Equal(409, (await Cancel(tooLate, source, "started-time")).Status);
        Assert.Equal(200, (await Cancel(desk, source, "desk")).Status);
        Assert.Equal(1, await Sql($"""
            SELECT COUNT(*) FROM booking.BookingChange c JOIN customer.Person p ON p.Id=c.ChangedByPersonId
            WHERE c.BookingId='{id}' AND p.LocalActorKey='dev-customer-02' AND c.Reason='Changed plans'
            """));
    }

    [LocalSqlFact]
    public async Task Overlapping_same_date_move_keeps_identity_quote_and_ordered_history()
    {
        var start = await StaffDay(10);
        using var host = new Host(1, now: start.AddHours(-2).AddSeconds(-1));
        using var client = host.CreateClient();
        var id = await Create(client, start, "move");
        var source = await Active(client, id);
        var target = start.AddMinutes(15);
        await Sql("UPDATE catalog.PriceVersion SET UnitPrice=950");
        try
        {
            var result = await Move(client, source, "move", target);
            Assert.True(result.Status == 200, result.Body);
            Assert.Equal(result, await Move(client, source, "move", target));
            Assert.Equal(409, (await Move(client, source, "move", start.AddMinutes(30))).Status);
            Assert.Equal(409, (await Cancel(client, source, "stale")).Status);
            var active = await Active(client, id);
            Assert.Equal(source.Item, active.Item);
            Assert.NotEqual(source.Reservation, active.Reservation);
            var detail = await View(client, id);
            Assert.Equal(800m, detail.GetProperty("total").GetDecimal());
            var list = detail.GetProperty("items")[0].GetProperty("reservations");
            Assert.Equal(2, list.GetArrayLength());
            Assert.Equal(source.Reservation, list[1].GetProperty("replacesReservationId").GetGuid());
            Assert.Equal(target, list[1].GetProperty("startUtc").GetDateTimeOffset());
            Assert.Single(detail.GetProperty("changes").EnumerateArray());
            Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{active.Reservation}' AND ReleasedAtUtc IS NULL"));
        }
        finally
        {
            await Sql("UPDATE catalog.PriceVersion SET UnitPrice=800");
        }
    }

    [LocalSqlFact]
    public async Task Failed_move_preserves_original_even_after_the_new_slots_were_inserted()
    {
        var start = await StaffDay(11);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "original");
        var source = await Active(client, id);
        var before = (await View(client, id)).GetRawText();
        var writes = await Writes();
        Assert.Equal(409, (await Move(client, source, "no-room", start.AddMinutes(45))).Status);
        await Sql("""
            CREATE TRIGGER booking.FailMove ON booking.BookingChange AFTER INSERT AS
            BEGIN
                THROW 51111, 'Abort after reservation', 1;
            END
            """);
        try
        {
            Assert.Equal(503, (await Move(client, source, "failure", start.AddMinutes(30))).Status);
        }
        finally
        {
            await Sql("DROP TRIGGER booking.FailMove");
        }
        Assert.Equal(before, (await View(client, id)).GetRawText());
        Assert.Equal(writes, await Writes());
        Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NULL"));
        Assert.Equal(409, (await Post(client, Body(1, start), "still-held")).Status);
        Assert.Equal(200, (await Move(client, source, "failure", start.AddMinutes(30))).Status);
    }

    [LocalSqlFact]
    public async Task A_month_boundary_requires_exact_approval_and_replaces_both_identifiers()
    {
        var start = await StaffDay(16);
        var next = await StaffDay(17);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "january");
        var source = await Active(client, id);
        var before = await View(client, id);
        var item = before.GetProperty("items")[0];
        object Quote(decimal total) => new
        {
            serviceVersionId = item.GetProperty("serviceVersionId").GetGuid(),
            priceVersionId = item.GetProperty("priceVersionId").GetGuid(),
            total,
            currency = before.GetProperty("currency").GetString()
        };

        await Sql("UPDATE catalog.PriceVersion SET UnitPrice=900");
        try
        {
            var original = before.GetRawText();
            var missing = await Move(client, source, "month", next);
            Assert.Equal(409, missing.Status);
            using var proposed = JsonDocument.Parse(missing.Body);
            var quote = proposed.RootElement.GetProperty("quote");
            Assert.Equal(900m, quote.GetProperty("total").GetDecimal());
            using var deskHost = new Host(2, staffStation: Station);
            using var desk = deskHost.CreateClient();
            Assert.Equal(409, (await Move(desk, source, "staff-approval", next, approval: quote)).Status);
            Assert.Equal(409, (await Move(client, source, "month", next, approval: Quote(850))).Status);
            Assert.Equal(original, (await View(client, id)).GetRawText());
            var response = await Move(client, source, "month", next, approval: quote);
            Assert.True(response.Status == 200, response.Body);
            Assert.Equal(response, await Move(client, source, "month", next, approval: quote));
            var previous = await View(client, id);
            Assert.Equal("Replaced", previous.GetProperty("status").GetString());
            Assert.Equal(800m, previous.GetProperty("total").GetDecimal());
            var newId = previous.GetProperty("replacementBookingId").GetGuid();
            Assert.NotEqual(id, newId);
            Assert.NotEqual(source.Item, (await Active(client, newId)).Item);
            var successor = await View(client, newId);
            Assert.Equal(id, successor.GetProperty("replacesBookingId").GetGuid());
            Assert.Equal("2030-02-01", successor.GetProperty("localDate").GetString());
            Assert.Equal(900m, successor.GetProperty("total").GetDecimal());
            Assert.Equal(1, await Sql($"""
                SELECT COUNT(*) FROM booking.BookingChange
                WHERE BookingId='{id}' AND ChangeType='Replace'
                  AND ApprovedByPersonId=ChangedByPersonId
                  AND CONVERT(decimal(19,4),JSON_VALUE(OldSnapshot,'$.total'))=800
                  AND CONVERT(decimal(19,4),JSON_VALUE(NewSnapshot,'$.total'))=900
                """));
            Assert.Equal(0, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NULL"));
        }
        finally
        {
            await Sql("UPDATE catalog.PriceVersion SET UnitPrice=800");
        }
    }

    [LocalSqlFact]
    public async Task Station_transfer_is_atomic_and_linked_even_when_the_date_is_unchanged()
    {
        var start = await StaffDay(12);
        var remote = await OtherStation(12);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "transfer");
        var source = await Active(client, id);
        var before = (await View(client, id)).GetRawText();
        await Sql("""
            CREATE TRIGGER booking.FailReplacement ON booking.BookingStatusHistory AFTER INSERT AS
            BEGIN
                IF EXISTS (SELECT 1 FROM inserted WHERE ToStatus='Replaced')
                    THROW 51112, 'Old appointment retirement failed', 1;
            END
            """);
        try
        {
            Assert.Equal(503, (await Move(client, source, "transfer", start, remote)).Status);
        }
        finally
        {
            await Sql("DROP TRIGGER booking.FailReplacement");
        }
        Assert.Equal(before, (await View(client, id)).GetRawText());
        Assert.Equal(0, await Sql($"SELECT COUNT(*) FROM booking.Booking WHERE ReplacesBookingId='{id}'"));
        Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NULL"));
        var success = await Move(client, source, "transfer", start, remote);
        Assert.True(success.Status == 200, success.Body);
        var prior = await View(client, id);
        var next = await View(client, prior.GetProperty("replacementBookingId").GetGuid());
        Assert.Equal(remote, next.GetProperty("stationId").GetGuid());
        Assert.Equal(id, next.GetProperty("replacesBookingId").GetGuid());
        Assert.Equal("Replaced", prior.GetProperty("status").GetString());
        Assert.Equal("Confirmed", next.GetProperty("status").GetString());
    }

    [LocalSqlFact]
    public async Task Racing_cancellation_and_move_commit_exactly_one_change()
    {
        var start = await StaffDay(13);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "contest");
        var source = await Active(client, id);
        var results = await Task.WhenAll(Cancel(client, source, "race-cancel"),
            Move(client, source, "race-move", start.AddMinutes(30)));
        Assert.Equal(new[] { 200, 409 }, results.Select(result => result.Status).Order().ToArray());
        Assert.Equal(1, await Sql($"SELECT COUNT(*) FROM booking.BookingChange WHERE BookingId='{id}'"));
        Assert.Equal(0, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NULL"));
        var detail = await View(client, id);
        var expected = results[0].Status == 200 ? "Cancelled" : "Confirmed";
        Assert.Equal(expected, detail.GetProperty("status").GetString());
        Assert.Equal(expected == "Cancelled" ? 0 : 2, await Sql($"""
            SELECT COUNT(*) FROM booking.BayReservationSlot s JOIN booking.BayReservation r ON r.Id=s.ReservationId
            WHERE r.BookingId='{id}' AND s.ReleasedAtUtc IS NULL
            """));
    }

    [LocalSqlFact]
    public async Task Late_staff_can_move_within_scope_and_stale_commands_cannot_release_the_new_interval()
    {
        var start = await StaffDay(14);
        using var host = new Host(1);
        using var client = host.CreateClient();
        var id = await Create(client, start, "staff-move");
        var source = await Active(client, id);
        using var deskHost = new Host(2, now: start.AddMinutes(-70), staffStation: Station);
        using var desk = deskHost.CreateClient();
        Assert.Equal(403, (await Move(desk, source, "remote", start.AddMinutes(30), Guid.NewGuid())).Status);
        var move = await Move(desk, source, "desk-move", start.AddMinutes(30));
        Assert.True(move.Status == 200, move.Body);
        Assert.Equal(move, await Move(desk, source, "desk-move", start.AddMinutes(30)));
        Assert.Equal(409, (await Cancel(client, source, "old-form")).Status);
        var current = await Active(client, id);
        Assert.NotEqual(current.Reservation, source.Reservation);
        Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{current.Reservation}' AND ReleasedAtUtc IS NULL"));
        Assert.Equal(1, await Sql($"SELECT COUNT(*) FROM booking.BookingChange WHERE BookingId='{id}' AND ApprovedByPersonId IS NULL"));
    }

    [LocalSqlFact]
    public async Task A_competitor_blocks_replacement_until_cancellation_releases_the_last_compatible_bay()
    {
        var original = await StaffDay(18);
        var target = await StaffDay(19);
        await Sql("""
            INSERT station.Closure (Id,StationId,BayId,StartUtc,EndUtc,Reason)
            SELECT NEWID(),StationId,Id,'20300203 08:00','20300203 09:00','Testing one staffed bay'
            FROM station.Bay WHERE BayCode<>'BAY-01'
            """);
        using var owner = new Host(1);
        using var client = owner.CreateClient();
        using var competitor = new Host(2);
        using var second = competitor.CreateClient();
        var id = await Create(client, original, "retained");
        var source = await Active(client, id);
        var other = await Post(second, Body(2, target), "blocking");
        Assert.True(other.Status == 201, other.Body);
        using var header = JsonDocument.Parse(other.Body);
        var held = await Active(second, header.RootElement.GetProperty("bookingId").GetGuid());
        var before = (await View(client, id)).GetRawText();
        Assert.Equal(409, (await Move(client, source, "waiting", target)).Status);
        Assert.Equal(before, (await View(client, id)).GetRawText());
        Assert.Equal(2, await Sql($"SELECT COUNT(*) FROM booking.BayReservationSlot WHERE ReservationId='{source.Reservation}' AND ReleasedAtUtc IS NULL"));
        Assert.Equal(200, (await Cancel(second, held, "release-last")).Status);
        var retry = await Move(client, source, "waiting", target);
        Assert.True(retry.Status == 200, retry.Body);
        Assert.Equal(retry, await Move(client, source, "waiting", target));
        Assert.Equal(1, await Sql($"SELECT COUNT(*) FROM booking.Booking WHERE ReplacesBookingId='{id}'"));
    }
}
