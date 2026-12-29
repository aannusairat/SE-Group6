using Microsoft.Extensions.Caching.Memory;
using Mms.Api.Domain;

namespace Mms.Api.Services;

public sealed class LoginAttempts : IDisposable
{
    private readonly MemoryCache attempts = new(new MemoryCacheOptions { SizeLimit = 10000 });
    private readonly object gate = new();

    public bool Allow(string email)
    {
        var key = User.NormalizeEmail(email);
        lock (gate)
        {
            if (!attempts.TryGetValue(key, out Counter? counter))
            {
                counter = new Counter();
                attempts.Set(key, counter, new MemoryCacheEntryOptions
                {
                    Size = 1,
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1)
                });
                if (!attempts.TryGetValue(key, out counter))
                    return false;
            }
            return counter!.Count++ < 5;
        }
    }

    private sealed class Counter
    {
        public int Count { get; set; }
    }

    public void Dispose() => attempts.Dispose();
}
