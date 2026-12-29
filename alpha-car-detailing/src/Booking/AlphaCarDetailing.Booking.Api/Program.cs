using System.Net;
using AlphaCarDetailing.Booking.Application;
using AlphaCarDetailing.Booking.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddHealthChecks();
builder.Services.ConfigureHttpJsonOptions(options => options.SerializerOptions.AllowDuplicateProperties = false);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IBookingStore>(_ => new SqlBookingStore(builder.Configuration["ALPHA_SQL_CONNECTION"]));
builder.Services.AddScoped<CreateBooking>();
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
app.Run();

public partial class Program { }
