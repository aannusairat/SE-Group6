using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore.Storage;

namespace Mms.Api.Services;

// A single API process owns these sessions. The cookie carries only a protected reference.
public sealed class SessionStore(TimeProvider clock) : IDisposable
{
    private sealed record Session(int UserId, DateTimeOffset Expires);
    private readonly Dictionary<string, Session> sessions = new();
    private readonly SemaphoreSlim gate = new(1, 1);

    // Keep validation outside the gap between a successful commit and session invalidation.
    // Callers acquire the SQLite transaction before entering this gate.
    public async Task CommitAndRevokeAsync(IDbContextTransaction transaction, int userId,
        CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await transaction.CommitAsync(cancellationToken);
            foreach (var entry in sessions.Where(s => s.Value.UserId == userId).ToArray())
                sessions.Remove(entry.Key);
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<string> CommitAndRotateAsync(IDbContextTransaction transaction, int userId,
        string? previousKey, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await transaction.CommitAsync(cancellationToken);
            var now = clock.GetUtcNow();
            foreach (var entry in sessions.Where(s => s.Value.Expires <= now).ToArray())
                sessions.Remove(entry.Key);

            if (previousKey != null)
                sessions.Remove(previousKey);
            var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
            sessions.Add(key, new Session(userId, now + AuthService.Lifetime));
            return key;
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task<bool> IsLiveAsync(string key, int userId, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            return sessions.TryGetValue(key, out var session)
                && session.UserId == userId && session.Expires > clock.GetUtcNow();
        }
        finally
        {
            gate.Release();
        }
    }

    public async Task RevokeAsync(string key, CancellationToken cancellationToken)
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            sessions.Remove(key);
        }
        finally
        {
            gate.Release();
        }
    }

    public void Dispose() => gate.Dispose();
}
