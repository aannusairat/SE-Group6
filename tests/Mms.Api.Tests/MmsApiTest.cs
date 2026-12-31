using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public abstract class MmsApiTest : IAsyncLifetime
{
    protected readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("mms-");
    protected readonly string password = Guid.NewGuid().ToString();
    protected readonly TestClock clock = new();
    protected readonly WebApplicationFactory<Program> host;
    protected readonly HttpClient admin;
    protected const string AdminEmail = "admin@example.invalid";
    protected const string StaffEmail = "staff@example.invalid";

    protected MmsApiTest()
    {
        host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.UseSetting("Database:Path", Path.Combine(directory.FullName, "test.db"))
                // Tests run cycles themselves.
                .UseSetting("Monitoring:IntervalSeconds", "0")
                .ConfigureLogging(logging => logging.ClearProviders().AddConsole())
                .ConfigureServices(services =>
                {
                    services.AddDataProtection().PersistKeysToFileSystem(directory);
                    services.AddSingleton<TimeProvider>(clock);
                }));
        admin = Client();
    }

    protected HttpClient Client(bool cookies = true) => host.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = cookies
    });

    public async Task InitializeAsync()
    {
        var options = new DbContextOptionsBuilder<MmsDbContext>()
            .UseSqlite(new SqliteConnectionStringBuilder
            {
                DataSource = Path.Combine(directory.FullName, "test.db"),
                Pooling = false
            }.ToString()).Options;
        await using var db = new MmsDbContext(options);
        await db.Database.MigrateAsync("InitialFacility");
        await db.Database.MigrateAsync();
        await db.Database.MigrateAsync();
        await using var scope = host.Services.CreateAsyncScope();
        var service = scope.ServiceProvider.GetRequiredService<AdministrationService>();
        var initial = new AccountChanges("Admin", AdminEmail, UserRole.Administrator, password);
        Assert.True(await service.BootstrapAsync(initial, default));
        Assert.False(await service.BootstrapAsync(initial, default));
    }

    public async Task DisposeAsync()
    {
        admin.Dispose();
        await using (var scope = host.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
            SqliteConnection.ClearPool((SqliteConnection)db.Database.GetDbConnection());
        }
        await host.DisposeAsync();
        directory.Delete(true);
    }

    protected static async Task<string> Token(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/csrf");
        Assert.True(response.Headers.CacheControl?.NoStore);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString()!;
    }

    protected static async Task<HttpResponseMessage> Write(HttpClient client, string path, object? body = null,
        HttpMethod? method = null, string? token = null)
    {
        using var request = new HttpRequestMessage(method ?? HttpMethod.Post, "/api/" + path);
        request.Headers.Add("X-CSRF-TOKEN", token ?? await Token(client));
        if (body != null)
            request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    protected async Task<string> Login(HttpClient client, string email = AdminEmail, string? secret = null)
    {
        using var response = await Write(client, "auth/login", new { email, password = secret ?? password });
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var cookie = response.Headers.GetValues("Set-Cookie").Single(s => s.StartsWith("__Host-MMS="));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=strict", cookie, StringComparison.OrdinalIgnoreCase);
        return cookie.Split(';')[0];
    }

    protected async Task RejectReplay(string cookie)
    {
        using var replay = Client(false);
        replay.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await replay.GetAsync("/api/users")).StatusCode);
    }

    protected object Account(string email = StaffEmail, string role = "Technician") =>
        new { fullName = "Staff", email, role, password };

    // Creates an account and signs it in. The administrator must be signed in.
    protected async Task<HttpClient> Staff(string email, string role)
    {
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "users", Account(email, role))).StatusCode);
        var client = Client();
        await Login(client, email);
        return client;
    }

    protected async Task<int> AddStaff(string role = "Technician")
    {
        using var response = await Write(admin, "users", Account(role: role));
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var users = (await admin.GetFromJsonAsync<PageResult<UserResponse>>("/api/users"))!.Items;
        return users!.Single(u => u.Email == StaffEmail).UserId;
    }

    protected sealed class TestClock : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public TimeZoneInfo Zone { get; set; } = TimeZoneInfo.Local;
        public override TimeZoneInfo LocalTimeZone => Zone;
        public override DateTimeOffset GetUtcNow() => Now;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => Now.UtcTicks;
    }
}
