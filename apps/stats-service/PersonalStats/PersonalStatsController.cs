using Microsoft.AspNetCore.Mvc;
using StatsService.Api;
using StatsService.Security;

namespace StatsService.PersonalStats;

/// <summary>
/// Tag <c>personal-stats</c> of the contract: the signed-in user's own statistics. Any user with a
/// valid token (the fallback policy in Program.cs); there is always a user here.
/// </summary>
[ApiController]
public class PersonalStatsController(PersonalStatsQuery query) : PersonalStatsControllerBase
{
    public override async Task<ActionResult<MyStats>> GetMyStats(CancellationToken cancellationToken = default)
    {
        var userId = User.FindFirst(Auth.UserIdClaim)?.Value;
        if (userId is null)
        {
            return Unauthorized();
        }
        return await query.GetAsync(userId, cancellationToken);
    }
}
