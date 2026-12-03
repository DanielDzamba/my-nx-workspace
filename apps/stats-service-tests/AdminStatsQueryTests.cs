using Microsoft.Extensions.DependencyInjection;
using StatsService.AdminStats;

namespace StatsService.Tests;

/// <summary>The statistics of all users, counted by the real PostgreSQL.</summary>
[Collection(StatsServiceCollection.Name)]
public class AdminStatsQueryTests(StatsServiceFixture app) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = StatsServiceFixture.Now;

    public Task InitializeAsync() => app.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task List_GivesEveryUserWithTheMostCompletedFirst()
    {
        await app.SeedAsync(
            (TestUsers.Bob, Now.AddDays(-2)),
            (TestUsers.Alice, Now.AddDays(-5)),
            (TestUsers.Alice, Now),
            (TestUsers.Alice, Now.AddDays(-1)));

        await using var scope = app.Services.CreateAsyncScope();
        var users = await scope.ServiceProvider.GetRequiredService<AdminStatsQuery>().ListAsync(CancellationToken.None);

        Assert.Collection(users,
            alice =>
            {
                Assert.Equal(TestUsers.Alice, alice.UserId);
                Assert.Equal(3, alice.CompletedCount);
                Assert.Equal(Now, alice.LastCompletedAt);
            },
            bob =>
            {
                Assert.Equal(TestUsers.Bob, bob.UserId);
                Assert.Equal(1, bob.CompletedCount);
                Assert.Equal(Now.AddDays(-2), bob.LastCompletedAt);
            });
    }

    [Fact]
    public async Task List_WithNothingCompleted_IsEmpty()
    {
        await using var scope = app.Services.CreateAsyncScope();
        var users = await scope.ServiceProvider.GetRequiredService<AdminStatsQuery>().ListAsync(CancellationToken.None);

        Assert.Empty(users);
    }
}
