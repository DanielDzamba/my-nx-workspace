using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using StatsService.Data;
using Testcontainers.PostgreSql;
using Testcontainers.RabbitMq;

namespace StatsService.Tests;

/// <summary>
/// The whole app, started once for all test classes of <see cref="StatsServiceCollection"/>, on a
/// real PostgreSQL and RabbitMQ in Docker (Testcontainers), like @SpringBootTest + @Testcontainers
/// in the Java services. Replaced for the tests: the clock (fixed "now") and the login
/// (<see cref="TestAuthHandler"/> instead of Auth0).
/// </summary>
public class StatsServiceFixture : WebApplicationFactory<Program>, IAsyncLifetime
{
    /// <summary>"Now" for every test: 3 December 2026, noon UTC.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();

    private readonly RabbitMqContainer _rabbitMq = new RabbitMqBuilder("rabbitmq:4-management-alpine").Build();

    public FakeTimeProvider Time { get; } = new(Now);

    public string RabbitMqUri => _rabbitMq.GetConnectionString();

    public async Task InitializeAsync()
    {
        await Task.WhenAll(_postgres.StartAsync(), _rabbitMq.StartAsync());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await DisposeAsync();
        await _postgres.DisposeAsync();
        await _rabbitMq.DisposeAsync();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("ConnectionStrings:StatsDb", _postgres.GetConnectionString());
        builder.UseSetting("ConnectionStrings:RabbitMq", _rabbitMq.GetConnectionString());
        builder.ConfigureTestServices(services =>
        {
            services.AddSingleton<TimeProvider>(Time);
            // The default scheme becomes the test login; Auth0 is not called
            services.AddAuthentication(TestAuthHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.SchemeName, null);
        });
    }

    /// <summary>Empties the table, so every test starts from a known state.</summary>
    public async Task ResetDatabaseAsync()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<StatsDbContext>().CompletedTodos.ExecuteDeleteAsync();
    }

    public async Task SeedAsync(params (string OwnerId, DateTimeOffset CompletedAt)[] rows)
    {
        await using var scope = Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<StatsDbContext>();
        db.CompletedTodos.AddRange(rows.Select((row, i) => new CompletedTodo
        {
            EventId = Guid.NewGuid(),
            TodoId = i + 1,
            OwnerId = row.OwnerId,
            CompletedAt = row.CompletedAt.UtcDateTime,
        }));
        await db.SaveChangesAsync();
    }
}

/// <summary>All test classes using the app share one instance and run one after another.</summary>
[CollectionDefinition(Name)]
public class StatsServiceCollection : ICollectionFixture<StatsServiceFixture>
{
    public const string Name = "stats-service";
}
