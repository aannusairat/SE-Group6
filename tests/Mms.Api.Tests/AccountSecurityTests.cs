using System.Net;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Mms.Api.Data;
using Mms.Api.Dtos;
using Xunit;

namespace Mms.Api.Tests;

public sealed class AccountSecurityTests : MmsApiTest
{
    private const string PasswordPath = "auth/change-password";
    private object Change(string replacement, string? current = null, int version = 1) =>
        new { currentPassword = current ?? password, newPassword = replacement, confirmation = replacement, expectedVersion = version };

    [Fact]
    public async Task ActivationRequiresAdministratorAndFreshLogin()
    {
        await Login(admin);
        var id = await AddStaff();
        using var staff = Client();
        var old = await Login(staff, StaffEmail);
        var path = $"users/{id}/reactivate";
        var activate = new { expectedVersion = 2 };
        Assert.Equal(HttpStatusCode.Forbidden, (await Write(staff, path, activate)).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, (await admin.PostAsJsonAsync("/api/" + path, activate)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, path, new { expectedVersion = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, $"users/{id}/deactivate", new { expectedVersion = 1 })).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Write(staff, path, activate)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, path, new { expectedVersion = 1 })).StatusCode);
        using var second = Client();
        await Login(second);
        var results = await Task.WhenAll(Write(admin, path, activate), Write(second, path, activate));
        Assert.Equal(new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict }, results.Select(r => r.StatusCode).Order());
        await RejectReplay(old);
        await Login(staff, StaffEmail);
        var current = await staff.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal(id, current!.UserId);
        Assert.Equal(3, current.Version);
        Assert.True(current.IsActive);
        Assert.Equal("Technician", current.Role);
    }

    [Fact]
    public async Task PasswordChangesInvalidateEverySessionAndRequireNewCredentials()
    {
        await Login(admin);
        await AddStaff();
        using var first = Client();
        using var second = Client();
        var cookie = await Login(first, StaffEmail);
        var other = await Login(second, StaffEmail);
        var replacement = Guid.NewGuid().ToString();
        var change = Change(replacement);
        Assert.Equal(HttpStatusCode.BadRequest, (await first.PostAsJsonAsync("/api/" + PasswordPath, change)).StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, (await Write(first, PasswordPath, Change(replacement, version: 2))).StatusCode);
        var invalid = await Write(first, PasswordPath, Change(replacement, Guid.NewGuid().ToString()));
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.DoesNotContain(replacement, await invalid.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, (await first.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(first, PasswordPath, change)).StatusCode);
        await RejectReplay(cookie);
        await RejectReplay(other);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Write(second, "auth/login", new { email = StaffEmail, password })).StatusCode);
        await Login(second, StaffEmail, replacement);
        var current = await second.GetFromJsonAsync<UserResponse>("/api/auth/me");
        Assert.Equal(2, current!.Version);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MmsDbContext>();
        var stored = await db.Users.SingleAsync(u => u.Email == StaffEmail);
        Assert.NotEqual(replacement, stored.PasswordHash);
        Assert.DoesNotContain(stored.PasswordHash, await second.GetStringAsync("/api/auth/me"));
    }

    [Fact]
    public async Task AdministratorsCannotResetTheirOwnPasswordInUserManagement()
    {
        await Login(admin);
        var self = (await admin.GetFromJsonAsync<UserResponse>("/api/auth/me"))!;
        var path = $"users/{self.UserId}";
        var replacement = Guid.NewGuid().ToString();
        object Update(int version, string? secret = null, string role = "Administrator") =>
            new { fullName = "Renamed", email = AdminEmail, role, password = secret, expectedVersion = version };

        foreach (var (secret, role) in new[] { (replacement, "Administrator"), (password, "Administrator"), (replacement, "Technician") })
        {
            using var denied = await Write(admin, path, Update(1, secret, role), HttpMethod.Put);
            var body = await denied.Content.ReadAsStringAsync();
            Assert.Equal(HttpStatusCode.BadRequest, denied.StatusCode);
            Assert.Contains("urn:mms:own-password", body);
            Assert.DoesNotContain(secret, body);
        }
        Assert.Equal(self, await admin.GetFromJsonAsync<UserResponse>("/api/auth/me"));
        Assert.Equal(HttpStatusCode.Conflict, (await Write(admin, path, Update(2, replacement), HttpMethod.Put)).StatusCode);

        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, path, Update(1), HttpMethod.Put)).StatusCode);
        Assert.Equal(2, (await admin.GetFromJsonAsync<UserResponse>("/api/auth/me"))!.Version);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, PasswordPath, Change(replacement, version: 2))).StatusCode);
        await Login(admin, AdminEmail, replacement);
    }

    [Fact]
    public async Task AnotherAdministratorCanResetAnAdministratorPassword()
    {
        await Login(admin);
        var id = (await admin.GetFromJsonAsync<UserResponse>("/api/auth/me"))!.UserId;
        await AddStaff("Administrator");
        using var other = Client();
        await Login(other, StaffEmail);
        using var second = Client();
        var old = await Login(second);
        var replacement = Guid.NewGuid().ToString();
        object Reset(int version) =>
            new { fullName = "Admin", email = AdminEmail, role = "Administrator", password = replacement, expectedVersion = version };

        Assert.Equal(HttpStatusCode.Conflict, (await Write(other, $"users/{id}", Reset(2), HttpMethod.Put)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(other, $"users/{id}", Reset(1), HttpMethod.Put)).StatusCode);
        await RejectReplay(old);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await Write(admin, "auth/login", new { email = AdminEmail, password })).StatusCode);
        await Login(admin, AdminEmail, replacement);
        Assert.Equal(HttpStatusCode.OK, (await other.GetAsync("/api/auth/me")).StatusCode);
    }

    [Fact]
    public async Task PasswordPolicyAndIdentityAreEnforced()
    {
        var replacement = Guid.NewGuid().ToString();
        Assert.Equal(HttpStatusCode.Unauthorized, (await Write(admin, PasswordPath, Change(replacement))).StatusCode);
        await Login(admin);
        foreach (var body in new object[] {
            Change(new string('a', 11)), Change(new string('a', 129)), Change(new string(' ', 12)),
            new { currentPassword = password, newPassword = replacement, expectedVersion = 1 },
            new { currentPassword = password, newPassword = replacement, confirmation = password, expectedVersion = 1 },
            new { currentPassword = password, newPassword = replacement, confirmation = replacement, expectedVersion = 1, userId = 2 }
        })
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, PasswordPath, body)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await admin.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(admin, PasswordPath, Change(new string('a', 128)))).StatusCode);
    }

    [Fact]
    public async Task PasswordAttemptsAreBoundToTheAccountAcrossSessions()
    {
        await Login(admin);
        using var other = Client();
        await Login(other);
        var change = Change(Guid.NewGuid().ToString(), "wrong");
        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.BadRequest, (await Write(admin, PasswordPath, change)).StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, (await Write(other, PasswordPath, change)).StatusCode);
        clock.Now += TimeSpan.FromMinutes(1);
        Assert.Equal(HttpStatusCode.NoContent, (await Write(other, PasswordPath, Change(Guid.NewGuid().ToString()))).StatusCode);
    }

    [Fact]
    public async Task ConcurrentPasswordChangesLeaveOneCredential()
    {
        await Login(admin);
        using var other = Client();
        await Login(other);
        var replacements = new[] { Guid.NewGuid().ToString(), Guid.NewGuid().ToString() };
        var results = await Task.WhenAll(Write(admin, PasswordPath, Change(replacements[0])),
            Write(other, PasswordPath, Change(replacements[1])));
        var winner = Array.FindIndex(results, r => r.StatusCode == HttpStatusCode.NoContent);
        Assert.InRange(winner, 0, 1);
        Assert.Contains(results[1 - winner].StatusCode, new[] { HttpStatusCode.Unauthorized, HttpStatusCode.Conflict });
        Assert.Equal(HttpStatusCode.Unauthorized, (await other.GetAsync("/api/auth/me")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await admin.GetAsync("/api/auth/me")).StatusCode);
        await Login(admin, AdminEmail, replacements[winner]);
        Assert.Equal(2, (await admin.GetFromJsonAsync<UserResponse>("/api/auth/me"))!.Version);
    }
}
