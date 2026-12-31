using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options => options.AddServerHeader = false);
builder.Services.AddHttpsRedirection(options =>
    options.HttpsPort = builder.Configuration.GetValue<int?>("HTTPS_PORT")
        ?? (builder.Environment.IsDevelopment() ? 7180 : 443));

builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .ConfigureApiBehaviorOptions(options =>
        options.InvalidModelStateResponseFactory = _ => new BadRequestObjectResult(
            new ProblemDetails { Status = 400, Title = "Check the submitted fields. Required text must be visible and within the length limit." }));
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();
builder.Services.AddScoped<HealthService>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SessionStore>();
builder.Services.AddSingleton<LoginAttempts>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddScoped<AdministrationService>();
builder.Services.AddScoped<MaintenanceService>();
builder.Services.AddScoped<WorkOrderService>();
builder.Services.AddScoped<ReportingService>();
builder.Services.AddScoped<MonitoringService>();
builder.Services.AddScoped<SensorWorker>();
builder.Services.AddScoped<SensorSetup>();
builder.Services.AddSingleton(Random.Shared);
builder.Services.AddOptions<MonitoringOptions>().BindConfiguration(MonitoringOptions.Section)
    .ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddHostedService<InternalScheduler>();
builder.Services.AddScoped<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddDbContext<MmsDbContext>((services, options) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var path = configuration["Database:Path"] ?? Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MMS", "mms.db");
    var fullPath = Path.GetFullPath(path);
    // Only EF tooling may provision a new database. Requests must open an existing file.
    if (EF.IsDesignTime)
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

    var connection = new SqliteConnectionStringBuilder
    {
        DataSource = fullPath,
        Mode = EF.IsDesignTime ? SqliteOpenMode.ReadWriteCreate : SqliteOpenMode.ReadWrite,
        ForeignKeys = true
    };
    options.UseSqlite(connection.ToString());
});

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "__Host-MMS";
        options.Cookie.Path = "/";
        options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.ExpireTimeSpan = AuthService.Lifetime;
        options.SlidingExpiration = false;
        options.Events.OnRedirectToLogin = context =>
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = context =>
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
        options.Events.OnValidatePrincipal = async context =>
        {
            var auth = context.HttpContext.RequestServices.GetRequiredService<AuthService>();
            if (context.Principal is null ||
                await auth.AuthorizeAsync(context.Principal, context.HttpContext.RequestAborted) is null)
                context.RejectPrincipal();
        };
    });
builder.Services.AddAuthorizationBuilder().SetFallbackPolicy(
    new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());
builder.Services.AddAntiforgery(options =>
{
    options.HeaderName = "X-CSRF-TOKEN";
    options.Cookie.Name = "__Host-MMS-CSRF";
    options.Cookie.Path = "/";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Strict;
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("login", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 20,
            Window = TimeSpan.FromMinutes(1)
        }));
    options.AddPolicy("health", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = 60,
            Window = TimeSpan.FromMinutes(1)
        }));
});

var app = builder.Build();
if (args is ["--bootstrap-admin"])
{
    var initial = new AccountRequest
    {
        FullName = app.Configuration["Bootstrap:FullName"] ?? "",
        Email = app.Configuration["Bootstrap:Email"] ?? "",
        Password = app.Configuration["Bootstrap:Password"],
        Role = nameof(UserRole.Administrator)
    };
    await using var scope = app.Services.CreateAsyncScope();
    var administration = scope.ServiceProvider.GetRequiredService<AdministrationService>();
    var created = !string.IsNullOrWhiteSpace(initial.Password)
        && Validator.TryValidateObject(initial, new ValidationContext(initial), null, true)
        && await administration.BootstrapAsync(initial.Changes(), CancellationToken.None);
    Console.WriteLine(created ? "Administrator created." : "Check bootstrap settings and ensure USERS is empty.");
    Environment.ExitCode = created ? 0 : 1;
    return;
}
if (args is ["--setup-sensors"])
{
    await using var scope = app.Services.CreateAsyncScope();
    try
    {
        var file = scope.ServiceProvider.GetRequiredService<IOptions<MonitoringOptions>>().Value.SensorFile;
        var result = await scope.ServiceProvider.GetRequiredService<SensorSetup>().RunAsync(file, CancellationToken.None);
        Console.WriteLine($"Sensors registered: {result.Registered}. Already registered: {result.Skipped}.");
        if (result.MissingTags.Count > 0)
            Console.WriteLine("No equipment has these tags, so their sensors were skipped: " + string.Join(", ", result.MissingTags));
    }
    catch (Exception error) when (error is IOException or UnauthorizedAccessException or JsonException or ArgumentException
        or OptionsValidationException or InvalidOperationException or SqliteException or DbUpdateException)
    {
        Console.WriteLine("No sensors were registered. " + error.Message);
        Environment.ExitCode = 1;
    }
    return;
}

app.UseExceptionHandler();
app.UseStatusCodePages();
if (app.Environment.IsDevelopment())
    app.MapOpenApi().AllowAnonymous();
else
    app.UseHsts();

app.UseHttpsRedirection();
app.Use(async (context, next) =>
{
    context.Response.Headers.XContentTypeOptions = "nosniff";
    await next();
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.MapControllers();
app.Run();

public partial class Program { }
