using ExamSphere.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ExamSphere.Controllers;

[Microsoft.AspNetCore.Authorization.AllowAnonymous]
[ApiController]
[Route("api/health")]
public class HealthController(AppDbContext dbContext) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        bool databaseAvailable;
        try
        {
            databaseAvailable = await dbContext.Database.CanConnectAsync(timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            databaseAvailable = false;
        }

        return StatusCode(databaseAvailable ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable, new
        {
            status = databaseAvailable ? "healthy" : "unhealthy",
            application = "ExamSphere",
            timestamp = DateTime.UtcNow,
            database = databaseAvailable ? "connected" : "unavailable"
        });
    }
}
