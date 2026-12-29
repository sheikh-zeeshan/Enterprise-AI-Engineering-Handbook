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
    app.MapPost("/api/bookings", async (BookingRequest request, HttpContext http, CreateBooking service,
        IConfiguration configuration, CancellationToken cancellation) =>
    {
        var remote = http.Connection.RemoteIpAddress;
        var actor = configuration["Booking:Actor"];
        if ((remote != null && !IPAddress.IsLoopback(remote)) || string.IsNullOrWhiteSpace(actor) || actor.Length > 100)
            return Results.Unauthorized();
        var key = http.Request.Headers["Idempotency-Key"];
        if (key.Count != 1)
            return Results.BadRequest();
        var result = await service.ExecuteAsync(actor, key.ToString(), request, cancellation);
        return Results.Content(result.Body, "application/json", statusCode: result.Code);
    });
}
app.Run();

public partial class Program { }
