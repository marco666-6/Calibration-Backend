using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Project.Infrastructure.Data;

namespace Project.Api.Controllers;

[AllowAnonymous]
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public sealed class HealthController : ControllerBase
{
    private readonly IDbConnectionFactory _dbConnectionFactory;
    private static readonly DateTime StartTime = DateTime.UtcNow;

    public HealthController(IDbConnectionFactory dbConnectionFactory)
    {
        _dbConnectionFactory = dbConnectionFactory;
    }

    /// <summary>
    /// Checks API health including database connectivity.
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status503ServiceUnavailable)]
    public IActionResult Get()
    {
        var checks = new Dictionary<string, ComponentHealth>();
        var dbHealth = CheckDatabase();
        checks["database"] = dbHealth;

        var status = dbHealth.Status == "Healthy" ? "Healthy" : "Unhealthy";
        var response = new HealthResponse(
            status,
            DateTime.UtcNow,
            DateTime.UtcNow - StartTime,
            GetAssemblyVersion(),
            checks);

        if (status != "Healthy")
            return StatusCode(StatusCodes.Status503ServiceUnavailable, response);

        return Ok(response);
    }

    /// <summary>
    /// Minimal health check for load balancers (no database check).
    /// </summary>
    [HttpGet("live")]
    [ProducesResponseType(typeof(HealthResponse), StatusCodes.Status200OK)]
    public IActionResult Live()
    {
        return Ok(new HealthResponse(
            "Healthy",
            DateTime.UtcNow,
            DateTime.UtcNow - StartTime,
            GetAssemblyVersion(),
            new Dictionary<string, ComponentHealth>()));
    }

    private ComponentHealth CheckDatabase()
    {
        try
        {
            using var connection = _dbConnectionFactory.CreateConnection();
            using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT 1";
            cmd.ExecuteScalar();
            return new ComponentHealth("Healthy", null);
        }
        catch (Exception ex)
        {
            return new ComponentHealth("Unhealthy", ex.Message);
        }
    }

    private static string GetAssemblyVersion()
    {
        return typeof(HealthController).Assembly.GetName().Version?.ToString() ?? "1.0.0";
    }
}

public record HealthResponse(
    string Status,
    DateTime Timestamp,
    TimeSpan Uptime,
    string Version,
    Dictionary<string, ComponentHealth> Checks
);

public record ComponentHealth(string Status, string? Message);
