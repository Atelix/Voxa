using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Voxa.WebApi.UnitTests.Api;

/// <summary>Outside Development the API refuses to start with settings that would leave it open.</summary>
public sealed class StartupTests
{
    [Fact]
    public void AShortBoardPasswordStopsTheApi()
    {
        using var api = new ProductionApi("kort-wachtwoord");

        var error = Assert.Throws<InvalidOperationException>(() => api.CreateClient());

        Assert.Contains("Admin:Password must be at least 16 characters", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("Smtp")]
    public void AMissingOrUnknownMailModeStopsTheApi(string? mode)
    {
        using var api = new ProductionApi("een-lang-genoeg-wachtwoord", mode);

        var error = Assert.Throws<InvalidOperationException>(() => api.CreateClient());

        Assert.Contains("Set Mail:Mode to Mailgun (real mail) or Outbox", error.Message, StringComparison.Ordinal);
    }

    private sealed class ProductionApi(string password, string? mailMode = "Outbox") : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting("ConnectionString", "Host=localhost;Database=none");
            builder.UseSetting("Codes:Pepper", "test-pepper");
            builder.UseSetting("Admin:Password", password);
            if (mailMode is not null)
            {
                builder.UseSetting("Mail:Mode", mailMode);
            }
        }
    }
}
