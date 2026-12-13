using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace AlphaCarDetailing.Booking.ComponentTests;

public class HealthEndpointTests
{
    [Fact]
    public async Task Booking_host_reports_healthy()
    {
        using var host = new WebApplicationFactory<Program>();
        using var client = host.CreateClient();
        using var response = await client.GetAsync("/health");
        Assert.Equal(System.Net.HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", await response.Content.ReadAsStringAsync());
    }
}
