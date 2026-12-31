using Mms.Api.Domain;

namespace Mms.Api.Services;

public sealed class LoginAttempts(TimeProvider clock)
{
    private const int Capacity = 10000;
    private readonly object gate = new();
    private readonly Dictionary<string, Counter> attempts = new(StringComparer.Ordinal);
    private readonly Queue<string> expirationOrder = new();

    public bool Allow(string email) => AllowKey(User.NormalizeEmail(email));

    public bool AllowPasswordChange(int userId) => AllowKey("change:" + userId);

    private bool AllowKey(string key)
    {
        lock (gate)
        {
            var now = clock.GetTimestamp();
            // Equal windows expire in insertion order. Each live key occupies one queue slot.
            while (expirationOrder.TryPeek(out var oldest)
                && clock.GetElapsedTime(attempts[oldest].Start, now) >= TimeSpan.FromMinutes(1))
            {
                expirationOrder.Dequeue();
                attempts.Remove(oldest);
            }

            if (!attempts.TryGetValue(key, out var counter))
            {
                if (attempts.Count == Capacity)
                    return false;

                attempts.Add(key, counter = new Counter(now));
                expirationOrder.Enqueue(key);
            }

            if (counter.Count >= 5)
                return false;
            counter.Count++;
            return true;
        }
    }

    private sealed class Counter(long start)
    {
        public long Start { get; } = start;
        public int Count { get; set; }
    }
}
