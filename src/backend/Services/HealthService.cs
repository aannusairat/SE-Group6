using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Mms.Api.Data;

namespace Mms.Api.Services;

public sealed class HealthService(MmsDbContext database, ILogger<HealthService> logger)
{
    public async Task<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await database.Facilities.AnyAsync(cancellationToken);
        }
        catch (SqliteException error)
        {
            logger.LogWarning("Database readiness check failed with SQLite code {Code}.", error.SqliteErrorCode);
            return false;
        }
    }
}
