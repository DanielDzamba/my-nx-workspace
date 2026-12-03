using Microsoft.Extensions.DependencyInjection;
using StatsService.PersonalStats;

namespace StatsService.Tests;

/// <summary>
/// The statistics of one user, counted by the real PostgreSQL. "Now" is fixed (<see cref="StatsServiceFixture.Now"/>:
/// 3 December 2026, noon UTC), so the expected days do not depend on when the test runs.
/// </summary>
[Collection(StatsServiceCollection.Name)]
public class PersonalStatsQueryTests(StatsServiceFixture app) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = StatsServiceFixture.Now;

    private static readonly DateOnly Today = DateOnly.FromDateTime(Now.UtcDateTime);

    public Task InitializeAsync() => app.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetMyStats_WithNothingCompleted_GivesSevenEmptyDays()
    {
        var stats = await QueryAsync(s => s.GetAsync(TestUsers.Alice, CancellationToken.None));

        Assert.Equal(7, stats.Days.Count);
        Assert.Equal(Today.AddDays(-6), stats.Days[0].Date);
        Assert.Equal(Today, stats.Days[^1].Date);
        Assert.All(stats.Days, day => Assert.Equal(0, day.Count));
        Assert.Equal(0, stats.Total);
        Assert.Equal(0, stats.Streak);
    }

    [Fact]
    public async Task GetMyStats_CountsOnlyTheUsersTodosPerDay()
    {
        await app.SeedAsync(
            (TestUsers.Alice, Now),
            (TestUsers.Alice, Now.AddDays(-1)),
            (TestUsers.Alice, Now.AddDays(-1)),
            (TestUsers.Alice, Now.AddDays(-3)),
            (TestUsers.Alice, Now.AddDays(-10)), // outside the 7 days, but in the total
            (TestUsers.Bob, Now));

        var stats = await QueryAsync(s => s.GetAsync(TestUsers.Alice, CancellationToken.None));

        //                  27.11 28.11 29.11 30.11 1.12 2.12 3.12
        Assert.Equal(new long[] { 0, 0, 0, 1, 0, 2, 1 }, stats.Days.Select(day => day.Count));
        Assert.Equal(5, stats.Total);
        Assert.Equal(2, stats.Streak); // today and yesterday; nothing on 1.12
    }

    [Fact]
    public async Task GetMyStats_StreakStillCountsFromYesterday_WhenNothingIsCompletedToday()
    {
        await app.SeedAsync(
            (TestUsers.Alice, Now.AddDays(-1)),
            (TestUsers.Alice, Now.AddDays(-2)),
            (TestUsers.Alice, Now.AddDays(-4)));

        var stats = await QueryAsync(s => s.GetAsync(TestUsers.Alice, CancellationToken.None));

        Assert.Equal(2, stats.Streak);
    }

    [Fact]
    public async Task GetMyStats_CountsCalendarDaysInUtc()
    {
        var midnight = new DateTimeOffset(Today.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
        await app.SeedAsync(
            (TestUsers.Alice, midnight.AddSeconds(-1)), // 2.12 23:59:59
            (TestUsers.Alice, midnight));               // 3.12 00:00:00

        var stats = await QueryAsync(s => s.GetAsync(TestUsers.Alice, CancellationToken.None));

        Assert.Equal(1, stats.Days[^2].Count);
        Assert.Equal(1, stats.Days[^1].Count);
    }

    /// <summary>Runs a query in its own scope (and so its own DbContext), like one request.</summary>
    private async Task<T> QueryAsync<T>(Func<PersonalStatsQuery, Task<T>> query)
    {
        await using var scope = app.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<PersonalStatsQuery>());
    }
}
