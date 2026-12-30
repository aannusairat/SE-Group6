using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Domain;
using Mms.Api.Dtos;
using Mms.Api.Services;
using Xunit;

namespace Mms.Api.Tests;

public sealed class AccountTests : MmsApiTest
{
    [Fact]
    public async Task LoginNormalizesEmailAndReturnsOnlyPublicAccountData()
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/auth/me")).StatusCode);
        await Login(admin, " ADMIN@Example.Invalid ");
        using var response = await admin.GetAsync("/api/auth/me");
        Assert.True(response.Headers.CacheControl?.NoStore);
        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal("Administrator", JsonDocument.Parse(body).RootElement.GetProperty("role").GetString());
        Assert.DoesNotContain(password, body);
        Assert.DoesNotContain("password", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("session", body, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task InvalidCredentialsAreGenericAndThrottledByNormalizedEmail()
    {
        for (var i = 0; i < 6; i++)
        {
            var email = i == 0 ? "unknown@example.invalid" : AdminEmail.ToUpperInvariant();
            using var result = await Write(admin, "auth/login", new { email, password = Guid.NewGuid() });
            Assert.Equal(HttpStatusCode.Unauthorized, result.StatusCode);
            Assert.Contains("Invalid email or password.", await result.Content.ReadAsStringAsync());
        }
        using var blocked = await Write(admin, "auth/login", new { email = AdminEmail, password });
        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    [Fact]
    public void FullAccountLimiterRejectsUntrackedKeys()
    {
        var attempts = new LoginAttempts(clock);
        for (var i = 0; i < 10000; i++)
            Assert.True(attempts.Allow($"staff{i}@example.invalid"));
        Assert.False(attempts.Allow("extra@example.invalid"));
    }

    [Fact]
    public async Task FailedAccountWritePreservesExistingSessionAndReturnsSafeError()
    {
        var cookie = await Login(admin);
        await AddStaff("Administrator");
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.ExecuteSqlRawAsync(
            "CREATE TRIGGER fail_update BEFORE UPDATE ON USERS BEGIN SELECT RAISE(ABORT, 'private failure'); END");
        using var response = await Write(admin, "users/1/deactivate", new { expectedVersion = 1 });
        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("private failure", body);
        Assert.DoesNotContain("SQLite", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(directory.FullName, body);
        using var replay = Client(false);
        replay.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await replay.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task IpLimitAppliesAcrossDifferentEmailAddresses()
    {
        var token = await Token(admin);
        for (var i = 0; i <= 20; i++)
        {
            using var response = await Write(admin, "auth/login", new { email = $"test{i}@example.invalid", password }, token: token);
            Assert.Equal(i < 20 ? HttpStatusCode.Unauthorized : HttpStatusCode.TooManyRequests, response.StatusCode);
        }
    }

    [Fact]
    public async Task LiveSessionCannotOverrideAccountChangesInDatabase()
    {
        var cookie = await Login(admin);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        await db.Database.ExecuteSqlRawAsync("UPDATE USERS SET role = 'Supervisor'");
        await RejectReplay(cookie);
        await db.Database.ExecuteSqlRawAsync("UPDATE USERS SET role = 'Administrator', is_active = 0");
        await RejectReplay(cookie);
    }

    private Task<HttpResponseMessage> RemoveAdmin(HttpClient client, int id, bool demote) =>
        demote ? Write(client, $"users/{id}", new { fullName = "Staff", email = StaffEmail, role = "Supervisor", expectedVersion = 1 }, HttpMethod.Put)
            : Write(client, $"users/{id}/deactivate", new { expectedVersion = 1 });

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task LastAdministratorIsProtected(bool demote)
    {
        await Login(admin);
        var id = await AddStaff("Administrator");
        using var other = Client();
        var cookie = await Login(other, StaffEmail);
        using var first = await Write(admin, "users/1/deactivate", new { expectedVersion = 1 });
        Assert.Equal(HttpStatusCode.NoContent, first.StatusCode);
        using var denied = await RemoveAdmin(other, id, demote);
        Assert.Equal(HttpStatusCode.Conflict, denied.StatusCode);
        Assert.Contains("active administrator", await denied.Content.ReadAsStringAsync());
        using var replay = Client(false);
        replay.DefaultRequestHeaders.Add("Cookie", cookie);
        Assert.Equal(HttpStatusCode.OK, (await replay.GetAsync("/api/users")).StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task AdministratorCanLeaveWhenAnotherRemains(bool demote)
    {
        await Login(admin);
        var id = await AddStaff("Administrator");
        using var other = Client();
        var cookie = await Login(other, StaffEmail);
        using var response = await RemoveAdmin(other, id, demote);
        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        await RejectReplay(cookie);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task ConcurrentChangesKeepOneAdministrator(bool firstDemotes, bool secondDemotes)
    {
        await Login(admin);
        var id = await AddStaff("Administrator");
        using var other = Client();
        await Login(other, StaffEmail);
        var results = await Task.WhenAll(
            firstDemotes ? Write(admin, "users/1", new { fullName = "Admin", email = AdminEmail, role = "Technician", expectedVersion = 1 }, HttpMethod.Put)
                : Write(admin, "users/1/deactivate", new { expectedVersion = 1 }),
            RemoveAdmin(other, id, secondDemotes));
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }, results.Select(r => r.StatusCode).Order());
        var remaining = results[0].StatusCode == HttpStatusCode.Conflict ? admin : other;
        var users = (await remaining.GetFromJsonAsync<PageResult<UserResponse>>("/api/users"))!.Items;
        Assert.Single(users!, u => u.IsActive && u.Role == "Administrator");
        foreach (var result in results)
            result.Dispose();
    }

    [Fact]
    public async Task RotationLogoutAndExpiryRejectPreviouslyIssuedCookies()
    {
        var first = await Login(admin);
        var second = await Login(admin);
        await RejectReplay(first);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, "auth/logout")).StatusCode);
        await RejectReplay(second);
        var third = await Login(admin);
        clock.Now += TimeSpan.FromMinutes(30);
        await RejectReplay(third);
    }

    [Fact]
    public async Task CsrfRequiredForLoginLogoutAndAccountWrites()
    {
        var credentials = new { email = AdminEmail, password };
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/auth/login", credentials)).StatusCode);
        var anonymous = await Token(admin);
        await Login(admin);
        Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, "auth/logout", token: anonymous)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/auth/logout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/users", Account())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PutAsJsonAsync("/api/users/1", Account())).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsync("/api/users/1/deactivate", null)).StatusCode);
    }

    [Theory]
    [InlineData("Supervisor")]
    [InlineData("Technician")]
    public async Task OnlyAdministratorsCanManageUsers(string role)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Write(admin, "users", Account())).StatusCode);
        await Login(admin);
        var id = await AddStaff(role);
        using var staff = Client();
        await Login(staff, StaffEmail);
        Assert.Equal(HttpStatusCode.Forbidden, (await staff.GetAsync("/api/users")).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(staff, "users", Account())).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(staff, $"users/{id}", new { fullName = "Staff", email = StaffEmail, role = "Administrator", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(staff, $"users/{id}/deactivate", new { expectedVersion = 1 })).StatusCode);
    }

    [Fact]
    public async Task AdminCreatesEditsAndValidatesAccounts()
    {
        await Login(admin);
        var id = await AddStaff();
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, "users", Account(" STAFF@example.invalid "))).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, $"users/{id}", new { fullName = "Staff", email = AdminEmail, role = "Technician", expectedVersion = 1 }, HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await Write(admin, "users/999/deactivate", new { expectedVersion = 1 })).StatusCode);
        foreach (var invalid in new object[] {
            Account("bad@"), Account("\"a b\"@example.invalid"), Account(role: "0"), Account(role: "Manager"),
            new { fullName = " ", email = StaffEmail, role = "Supervisor", password },
            new { fullName = "Name", email = StaffEmail, role = "Supervisor", password = "short" },
            new { fullName = "Name", email = StaffEmail, role = "Supervisor", password, isActive = true }
        })
        {
            using var response = await Write(admin, "users", invalid);
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
            Assert.DoesNotContain(password, await response.Content.ReadAsStringAsync());
        }

        var changes = new { fullName = "Updated", email = " New@example.invalid ", role = "Technician", expectedVersion = 1 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{id}", changes, HttpMethod.Put)).StatusCode);
        using var staff = Client();
        await Login(staff, "new@example.invalid");
        var current = await staff.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal("Updated", current!.FullName);
        Assert.Equal(id, current.UserId);
        Assert.DoesNotContain("password", await admin.GetStringAsync("/api/users"), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task RoleAndPasswordChangesRevokeAllSessionsAndDeactivationPreservesAccount()
    {
        await Login(admin);
        var id = await AddStaff();
        using var staff = Client();
        using var other = Client();
        var first = await Login(staff, StaffEmail);
        var second = await Login(other, StaffEmail);
        var promote = new { fullName = "Staff", email = StaffEmail, role = "Administrator", expectedVersion = 1 };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{id}", promote, HttpMethod.Put)).StatusCode);
        await RejectReplay(first);
        await RejectReplay(second);
        var third = await Login(staff, StaffEmail);
        Assert.Equal(HttpStatusCode.OK, (await staff.GetAsync("/api/users")).StatusCode);
        var replacement = Guid.NewGuid().ToString();
        var reset = new { fullName = "Staff", email = StaffEmail, role = "Administrator", expectedVersion = 2, password = replacement };
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{id}", reset, HttpMethod.Put)).StatusCode);
        await RejectReplay(third);
        var last = await Login(staff, StaffEmail, replacement);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{id}/deactivate", new { expectedVersion = 3 })).StatusCode);
        await RejectReplay(last);
        using var denied = await Write(staff, "auth/login", new { email = StaffEmail, password = replacement });
        Assert.Equal(HttpStatusCode.Unauthorized, denied.StatusCode);
        var users = (await admin.GetFromJsonAsync<PageResult<UserResponse>>("/api/users"))!.Items;
        Assert.False(users!.Single(u => u.UserId == id).IsActive);
    }

    [Fact]
    public async Task MigrationPreservesFacilityAndEnforcesAccountConstraintsAndHashing()
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        Assert.Equal(1, await db.Facilities.CountAsync());
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var account = await db.Users.SingleAsync();
        Assert.NotEqual(password, account.PasswordHash);
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher<User>>();
        Assert.Equal(PasswordVerificationResult.Success, hasher.VerifyHashedPassword(account, account.PasswordHash, password));
        foreach (var sql in new[] {
            "UPDATE USERS SET role = 'Invalid'", "UPDATE USERS SET is_active = 2",
            "UPDATE USERS SET email = 'UPPER@example.invalid'", "UPDATE USERS SET password_hash = ''",
            "INSERT INTO USERS (full_name,email,password_hash,role,is_active) SELECT full_name,email,password_hash,role,is_active FROM USERS"
        })
        {
            var error = await Assert.ThrowsAsync<SqliteException>(() => db.Database.ExecuteSqlRawAsync(sql));
            Assert.Equal(19, error.SqliteErrorCode);
        }
    }

    [Fact]
    public async Task ConcurrentPasswordResetCannotLeaveAnOldPasswordSessionLive()
    {
        await Login(admin);
        var id = await AddStaff();
        using var staff = Client();
        var newPassword = Guid.NewGuid().ToString();
        var reset = new { fullName = "Staff", email = StaffEmail, role = "Technician", expectedVersion = 1, password = newPassword };
        var signIn = Write(staff, "auth/login", new { email = StaffEmail, password });
        using var change = await Write(admin, $"users/{id}", reset, HttpMethod.Put);
        using var login = await signIn;
        Assert.Equal(HttpStatusCode.NoContent, change.StatusCode);
        Assert.Contains(login.StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Unauthorized });
        Assert.Equal(HttpStatusCode.Unauthorized, (await staff.GetAsync("/api/auth/me")).StatusCode);
        await Login(staff, StaffEmail, newPassword);
    }

    [Fact]
    public async Task ConcurrentCreatesAdmitOneNormalizedEmail()
    {
        await Login(admin);
        using var other = Client();
        await Login(other);
        var results = await Task.WhenAll(Write(admin, "users", Account()), Write(other, "users", Account(StaffEmail.ToUpperInvariant())));
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }, results.Select(r => r.StatusCode).Order());
        foreach (var result in results)
            result.Dispose();
    }
}
