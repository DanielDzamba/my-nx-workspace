using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StatsService.Api;
using StatsService.Security;

namespace StatsService.AdminStats;

/// <summary>
/// Tag <c>admin-stats</c> of the contract: statistics of all users. The policy on the class covers
/// every action, also ones added later (Spring: @PreAuthorize("hasRole('ADMIN')") on the class).
/// </summary>
[ApiController]
[Authorize(Policy = Auth.AdminPolicy)]
public class AdminStatsController(AdminStatsQuery query) : AdminStatsControllerBase
{
    public override async Task<ActionResult<UserStatsList>> ListUserStats(CancellationToken cancellationToken = default)
    {
        return new UserStatsList { Items = await query.ListAsync(cancellationToken) };
    }
}
