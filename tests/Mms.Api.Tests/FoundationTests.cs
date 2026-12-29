using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class FoundationTests : IAsyncLifetime
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
    private readonly string databasePath;
    private readonly WebApplicationFactory<Program> application;
    private readonly HttpClient client;

    public FoundationTests()
    {
        databasePath = Path.Combine(directory, "data", "test.db");
        application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Database:Path", databasePath)
                .ConfigureServices(services => services.AddDataProtection()
                    .PersistKeysToFileSystem(new DirectoryInfo(directory)))
                .ConfigureLogging(logging => logging.ClearProviders().AddConsole()));
        client = application.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
    }

    public Task InitializeAsync() => Task.CompletedTask;

    private async Task MigrateAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        var connection = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false
        };
        var options = new DbContextOptionsBuilder<MmsDbContext>().UseSqlite(connection.ToString()).Options;
        await using var db = new MmsDbContext(options);
        await db.Database.MigrateAsync();
    }

    public async Task DisposeAsync()
    {
        client.Dispose();
        using (var scope = application.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
            SqliteConnection.ClearPool((SqliteConnection)db.Database.GetDbConnection());
        }
        await application.DisposeAsync();
        if (Directory.Exists(directory))
            Directory.Delete(directory, recursive: true);
    }

    [Fact]
    public async Task HealthReportsReadyAfterMigration()
    {
        await MigrateAsync();

        using var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(new HealthResponse("healthy"), await response.Content.ReadFromJsonAsync<HealthResponse>());
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
    }

    [Fact]
    public async Task HealthDoesNotCreateMissingDatabase()
    {
        using var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.False(Directory.Exists(Path.GetDirectoryName(databasePath)));

        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        using var second = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, second.StatusCode);
        Assert.False(File.Exists(databasePath));
    }

    [Fact]
    public async Task MissingSchemaReturnsSafeServiceUnavailable()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(databasePath)!);
        await File.WriteAllBytesAsync(databasePath, []);
        using var response = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("SQLite", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("FACILITY", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(directory, body);
    }

    [Fact]
    public async Task MigrationEnforcesOneFacilityAndForeignKeys()
    {
        using var scope = application.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await MigrateAsync();
        Assert.Equal(1, (await db.Facilities.SingleAsync()).FacilityId);
        await db.Database.OpenConnectionAsync();
        await using var command = db.Database.GetDbConnection().CreateCommand();
        command.CommandText = "PRAGMA foreign_keys";
        Assert.Equal(1L, await command.ExecuteScalarAsync());

        db.Facilities.Add(new Facility { FacilityId = 2, Name = "Second", Location = "Test" });
        var error = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.Equal(275, Assert.IsType<SqliteException>(error.InnerException).SqliteExtendedErrorCode);
    }

    [Fact]
    public async Task HealthRejectsExcessiveRequests()
    {
        await MigrateAsync();
        for (var i = 0; i < 60; i++)
        {
            using var response = await client.GetAsync("/api/health");
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        using var limited = await client.GetAsync("/api/health");
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task HttpRedirectsToHttps()
    {
        using var response = await client.GetAsync("http://localhost/api/health");
        Assert.Equal(HttpStatusCode.TemporaryRedirect, response.StatusCode);
        Assert.Equal("https://localhost:7180/api/health", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task ControllersRequireAuthenticationAndAntiforgeryByDefault()
    {
        await using var host = application.WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => services.AddControllers()
                .AddApplicationPart(typeof(SecurityProbeController).Assembly)));
        using var probe = host.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        using var read = await probe.GetAsync("/api/probe");
        Assert.Equal(HttpStatusCode.Unauthorized, read.StatusCode);
        // Even a valid test ticket cannot bypass the missing live-account check.
        var scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = host.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1")], scheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), scheme);
        probe.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={options.TicketDataFormat.Protect(ticket)}");
        using var authenticated = await probe.GetAsync("/api/probe");
        Assert.Equal(HttpStatusCode.Unauthorized, authenticated.StatusCode);

        using var write = await probe.PostAsync("/api/probe", null);
        Assert.Equal(HttpStatusCode.BadRequest, write.StatusCode);
    }

    [Fact]
    public async Task DevelopmentOpenApiListsHealth()
    {
        var document = await client.GetStringAsync("/openapi/v1.json");
        Assert.Contains("/api/health", document);
    }

    [Fact]
    public async Task ProductionDoesNotExposeOpenApi()
    {
        await using var production = application.WithWebHostBuilder(builder =>
            builder.UseEnvironment("Production").UseSetting("AllowedHosts", "mms.example.invalid"));
        using var https = production.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        https.DefaultRequestHeaders.Host = "mms.example.invalid";
        using var response = await https.GetAsync("/openapi/v1.json");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.True(response.Headers.Contains("Strict-Transport-Security"));
    }

    [Fact]
    public void CookieAndAntiforgeryDefaultsAreRestricted()
    {
        var services = application.Services;
        var auth = services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(CookieAuthenticationDefaults.AuthenticationScheme);
        Assert.Equal("__Host-MMS", auth.Cookie.Name);
        Assert.Equal(CookieSecurePolicy.Always, auth.Cookie.SecurePolicy);
        Assert.True(auth.Cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Strict, auth.Cookie.SameSite);
        Assert.False(auth.SlidingExpiration);
        Assert.Equal(TimeSpan.FromMinutes(30), auth.ExpireTimeSpan);
        Assert.Null(auth.Cookie.Domain);
        Assert.Equal("/", auth.Cookie.Path);
        var csrf = services.GetRequiredService<IOptions<AntiforgeryOptions>>().Value;
        Assert.Equal("X-CSRF-TOKEN", csrf.HeaderName);
        Assert.Equal(CookieSecurePolicy.Always, csrf.Cookie.SecurePolicy);
        Assert.Equal("__Host-MMS-CSRF", csrf.Cookie.Name);
        Assert.Equal("/", csrf.Cookie.Path);
        Assert.Null(csrf.Cookie.Domain);
        Assert.True(csrf.Cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Strict, csrf.Cookie.SameSite);
        Assert.NotNull(services.GetRequiredService<IOptions<AuthorizationOptions>>().Value.FallbackPolicy);
    }

    [Fact]
    public void IdentityHasherSaltsAndVerifiesPasswords()
    {
        using var scope = application.Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        var account = new User
        {
            FullName = "Test User", Email = "test@example.invalid",
            PasswordHash = string.Empty, Role = UserRole.Technician
        };
        var input = Guid.NewGuid().ToString();
        var hash = hasher.HashPassword(account, input);
        Assert.NotEqual(input, hash);
        Assert.NotEqual(hash, hasher.HashPassword(account, input));
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(account, hash, input));
        Assert.Equal(PasswordVerificationResult.Failed, hasher.VerifyHashedPassword(account, hash, input + "x"));
    }
}

// Test-only routes exercise the host policies without exposing a business endpoint.
[ApiController]
[Route("api/probe")]
public sealed class SecurityProbeController : ControllerBase
{
    [HttpGet]
    public IActionResult Read() => Ok();

    [HttpPost]
    [AllowAnonymous]
    public IActionResult Write() => Ok();
}
