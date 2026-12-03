using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using StatsService.Api;
using StatsService.Security;

namespace StatsService.Tests;

/// <summary>
/// The REST API over HTTP, like the frontend calls it: routing, authentication and authorization,
/// JSON. Spring equivalent: @SpringBootTest + MockMvc. The numbers themselves are tested in the
/// query tests (<see cref="PersonalStatsQueryTests"/>, <see cref="AdminStatsQueryTests"/>); here
/// only that the right user's data comes back.
/// </summary>
[Collection(StatsServiceCollection.Name)]
public class StatsApiTests(StatsServiceFixture app) : IAsyncLifetime
{
    public Task InitializeAsync() => app.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Theory]
    [InlineData("/api/stats/me")]
    [InlineData("/api/stats/users")]
    public async Task WithoutAToken_Returns401(string path)
    {
        var response = await app.CreateClient().GetAsync(path);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetMyStats_ReturnsTheCallersStats()
    {
        await app.SeedAsync(
            (TestUsers.Alice, StatsServiceFixture.Now),
            (TestUsers.Alice, StatsServiceFixture.Now),
            (TestUsers.Bob, StatsServiceFixture.Now));

        var response = await app.CreateClientAs(TestUsers.Alice).GetAsync("/api/stats/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var stats = await response.Content.ReadFromJsonAsync<MyStats>();
        Assert.NotNull(stats);
        Assert.Equal(2, stats.Total);
    }

    [Fact]
    public async Task ListUserStats_AsAUserWithoutTheAdminRole_Returns403()
    {
        var response = await app.CreateClientAs(TestUsers.Alice).GetAsync("/api/stats/users");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task ListUserStats_AsAnAdmin_ReturnsTheItemsArrayOfTheContract()
    {
        await app.SeedAsync((TestUsers.Alice, StatsServiceFixture.Now), (TestUsers.Bob, StatsServiceFixture.Now));

        var response = await app.CreateClientAs(TestUsers.Bob, Auth.AdminRole).GetAsync("/api/stats/users");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // Raw JSON on purpose: checks the field name on the wire ("items"), which the frontend reads
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(2, json.RootElement.GetProperty("items").GetArrayLength());
    }

    [Fact]
    public async Task OpenApiDocument_NeedsNoToken()
    {
        var response = await app.CreateClient().GetAsync("/openapi/v1.json");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}
