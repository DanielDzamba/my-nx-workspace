using Microsoft.EntityFrameworkCore;
using StatsService.Api;
using StatsService.Data;

namespace StatsService.PersonalStats;

/// <summary>
/// Statistics of one user, read from <see cref="StatsDbContext"/>. Scoped (Program.cs), like the
/// DbContext it uses. Spring equivalent: a @Service with @Transactional(readOnly = true).
/// </summary>
public class PersonalStatsQuery(StatsDbContext db, TimeProvider time)
{
    private const int DaysShown = 7;

    public async Task<MyStats> GetAsync(string userId, CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var firstDay = today.AddDays(-(DaysShown - 1));
        var since = firstDay.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // Nothing runs yet: a query is only built here, like a Specification in Spring Data
        var mine = db.CompletedTodos.AsNoTracking().Where(c => c.OwnerId == userId);

        // 1) Completed per day in the last 7 days, counted by the database (GROUP BY)
        var perDay = await mine
            .Where(c => c.CompletedAt >= since)
            .GroupBy(c => c.CompletedAt.Date)
            .Select(g => new { Day = g.Key, Count = g.LongCount() })
            .ToDictionaryAsync(x => DateOnly.FromDateTime(x.Day), x => x.Count, ct);

        // 2) All of them (SELECT count(*))
        var total = await mine.LongCountAsync(ct);

        // 3) The days with at least one completed todo, for the streak
        var activeDays = (await mine
                .Select(c => c.CompletedAt.Date)
                .Distinct()
                .ToListAsync(ct))
            .Select(DateOnly.FromDateTime)
            .ToHashSet();

        return new MyStats
        {
            // Every day of the window, also those without a completed todo (count 0)
            Days = Enumerable.Range(0, DaysShown)
                .Select(i => firstDay.AddDays(i))
                .Select(day => new DailyCount { Date = day, Count = perDay.GetValueOrDefault(day) })
                .ToList(),
            Total = total,
            Streak = Streak(activeDays, today),
        };
    }

    /// <summary>
    /// Consecutive active days ending today, or yesterday when nothing has been completed today
    /// yet (the streak is not lost until the day is over). 0 when neither.
    /// </summary>
    private static int Streak(HashSet<DateOnly> activeDays, DateOnly today)
    {
        var day = activeDays.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;
        while (activeDays.Contains(day))
        {
            streak++;
            day = day.AddDays(-1);
        }
        return streak;
    }
}
