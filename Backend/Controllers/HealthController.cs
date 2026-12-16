using DbptcSpms.Api.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DbptcSpms.Api.Controllers;

[ApiController]
[Route("health")]
public sealed class HealthController(AppDbContext dbContext) : ControllerBase
{
    /// <summary>
    /// Checks API readiness and PostgreSQL database connectivity.
    /// </summary>
    [HttpGet]
    [AllowAnonymous]
    [ProducesResponseType(typeof(HealthStatusResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthStatusResponse), StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<HealthStatusResponse>> GetHealth(CancellationToken ct)
    {
        bool canConnect;
        try
        {
            canConnect = await dbContext.Database.CanConnectAsync(ct);
        }
        catch
        {
            canConnect = false;
        }

        var response = new HealthStatusResponse(
            Status: canConnect ? "Healthy" : "Degraded",
            Database: canConnect ? "Connected" : "Unreachable",
            TimestampUtc: DateTimeOffset.UtcNow);

        return canConnect
            ? Ok(response)
            : StatusCode(StatusCodes.Status503ServiceUnavailable, response);
    }
}

public sealed record HealthStatusResponse(
    string Status,
    string Database,
    DateTimeOffset TimestampUtc);
