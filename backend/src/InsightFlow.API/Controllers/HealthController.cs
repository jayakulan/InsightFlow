using InsightFlow.Infrastructure.Persistence.Context;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace InsightFlow.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class HealthController(InsightFlowDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [AllowAnonymous]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        bool dbConnected;
        try
        {
            dbConnected = await dbContext.Database.CanConnectAsync(cancellationToken);
        }
        catch
        {
            dbConnected = false;
        }

        return Ok(new
        {
            status = "healthy",
            service = "InsightFlow.API",
            version = "1.0.0-phase1",
            database = dbConnected ? "connected" : "disconnected",
            timestampUtc = DateTime.UtcNow
        });
    }
}
