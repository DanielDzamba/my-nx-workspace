using Microsoft.EntityFrameworkCore;
using StatsService.Api;
using StatsService.Data;

namespace StatsService.AdminStats;

/// <summary>Statistics of all users, for admins. Scoped (Program.cs), like the DbContext it uses.</summary>
public class AdminStatsQuery(StatsDbContext db)
{
    public async Task<List<UserStats>> ListAsync(CancellationToken ct)
    {
        var rows = await db.CompletedTodos.AsNoTracking()
            .GroupBy(c => c.OwnerId)
            .Select(g => new
            {
                UserId = g.Key,
                CompletedCount = g.LongCount(),
                LastCompletedAt = g.Max(c => c.CompletedAt),
            })
            .OrderByDescending(u => u.CompletedCount)
            .ThenBy(u => u.UserId)
            .ToListAsync(ct);

        // Mapping to the contract's DTO in memory: DateTime → DateTimeOffset has no SQL translation
        return rows
            .Select(r => new UserStats
            {
                UserId = r.UserId,
                CompletedCount = r.CompletedCount,
                LastCompletedAt = new DateTimeOffset(r.LastCompletedAt, TimeSpan.Zero),
            })
            .ToList();
    }
}
