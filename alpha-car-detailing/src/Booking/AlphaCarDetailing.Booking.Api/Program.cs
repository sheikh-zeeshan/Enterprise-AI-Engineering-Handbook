using System.Net;
using AlphaCarDetailing.Booking.Application;
using AlphaCarDetailing.Booking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IBookingStore>(_ => new SqlBookingStore(builder.Configuration["ALPHA_SQL_CONNECTION"]));
builder.Services.AddScoped<CreateBooking>();
builder.Services.AddScoped<AmendBooking>();
var app = builder.Build();
app.MapHealthChecks("/health");
if (app.Environment.IsDevelopment())
{
    var bookings = app.MapGroup("/api/bookings");
    bookings.AddEndpointFilter(async (context, next) =>
    {
        var http = context.HttpContext;
        var remote = http.Connection.RemoteIpAddress;
        var actor = app.Configuration["Booking:Actor"];
        if ((remote != null && !IPAddress.IsLoopback(remote)) || string.IsNullOrWhiteSpace(actor) || actor.Length > 100)
            return Results.Unauthorized();
        http.Items["Booking:Actor"] = actor;
        http.Response.Headers.CacheControl = "no-store";
        return await next(context);
    });
    bookings.MapGet("/{id:guid}", async (Guid id, HttpContext http, IBookingStore store, CancellationToken cancellation) =>
    {
        var result = await store.ViewAsync((string)http.Items["Booking:Actor"]!, id, cancellation);
        return Results.Content(result.Body, "application/json", statusCode: result.Code);
    });
    var items = bookings.MapGroup("/{id:guid}/items/{itemId:guid}");
    items.MapPost("/cancellations", (Guid id, Guid itemId, Cancellation body, HttpContext http,
        AmendBooking service, CancellationToken token) =>
        Amend(id, itemId, body.ReservationId, body.Reason, null, http, service, token));
    items.MapPost("/reschedules", (Guid id, Guid itemId, Reschedule body, HttpContext http,
        AmendBooking service, CancellationToken token) =>
        Amend(id, itemId, body.ReservationId, body.Reason, body, http, service, token));

    bookings.MapPost("", async (BookingRequest request, HttpContext http, CreateBooking service,
        CancellationToken cancellation) =>
    {
        var key = http.Request.Headers["Idempotency-Key"];
        if (key.Count != 1)
            return Results.BadRequest();
        var result = await service.ExecuteAsync((string)http.Items["Booking:Actor"]!, key.ToString(), request, cancellation);
        return Results.Content(result.Body, "application/json", statusCode: result.Code);
    });
}
static async Task<IResult> Amend(Guid id, Guid itemId, Guid reservationId, string reason, Reschedule? move,
    HttpContext context, AmendBooking service, CancellationToken token)
{
    var key = context.Request.Headers["Idempotency-Key"];
    if (key.Count != 1)
        return Results.BadRequest();
    var actor = (string)context.Items["Booking:Actor"]!;
    var config = context.RequestServices.GetRequiredService<IConfiguration>();
    Guid? staffStation = null;
    if (actor == config["Booking:StaffActor"])
    {
        if (!Guid.TryParse(config["Booking:StaffStationId"], out var scope) || scope == Guid.Empty)
            return Results.StatusCode(403);
        staffStation = scope;
    }
    var command = new Amendment(id, itemId, reservationId, reason, move, staffStation);
    var result = await service.ExecuteAsync(actor, key.ToString(), command, token);
    return Results.Content(result.Body, "application/json", statusCode: result.Code);
}

app.Run();

public partial class Program { }
