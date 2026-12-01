using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Voxa.WebApi.UnitTests.Api;

/// <summary>Hosts the whole API in memory, in Development (no migrations), on an EF in-memory database.</summary>
public sealed class TestApi : WebApplicationFactory<Program>
{
    public const string Password = "test-board-password";
    public const string ImportKey = "test-import-key-0123456789abcdef0123456789";
    public const string WebhookKey = "test-webhook-signing-key";

    /// <summary>
    /// A test sets the client's network address with this header, as the forwarded-headers middleware does behind the
    /// proxy. It exists only in this test host; the API itself never reads a client-chosen address.
    /// </summary>
    public const string ClientAddressHeader = "X-Test-Client-Address";

    private readonly string _database = Guid.NewGuid().ToString();

    /// <summary>The API's storage folder for this test host, removed when it is disposed.</summary>
    public string StoragePath { get; } = Path.Combine(Path.GetTempPath(), "voxa-api-test-" + Guid.NewGuid().ToString("N"));

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseEnvironment("Development");
        builder.UseSetting("APP_VERSION", "1.2.3");
        builder.UseSetting("Admin:Password", Password);
        builder.UseSetting("Import:ApiKey", ImportKey);
        builder.UseSetting("Mail:Mailgun:WebhookSigningKey", WebhookKey);
        builder.UseSetting("Storage:Path", StoragePath);
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter>(new ClientAddressFilter());
            // Drop the Npgsql registration from Program.cs, or EF sees two database providers.
            services.RemoveAll<DbContextOptions<VoxaContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<VoxaContext>>();
            services.AddDbContext<VoxaContext>(options => options.UseInMemoryDatabase(_database));
        });
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(StoragePath))
        {
            Directory.Delete(StoragePath, recursive: true);
        }
    }

    private sealed class ClientAddressFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            _ = app.Use(static (context, nextMiddleware) =>
            {
                if (IPAddress.TryParse(context.Request.Headers[ClientAddressHeader].ToString(), out var address))
                {
                    context.Connection.RemoteIpAddress = address;
                }

                return nextMiddleware(context);
            });
            next(app);
        };
    }
}
