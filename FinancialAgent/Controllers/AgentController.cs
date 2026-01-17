using Microsoft.AspNetCore.Mvc;
using FinancialAgent.Services;

namespace FinancialAgent.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AgentController : ControllerBase
{
    private readonly AgentOrchestrator _orchestrator;
    private readonly ILogger<AgentController> _logger;
    private readonly string _webhookToken;

    public AgentController(
        AgentOrchestrator orchestrator,
        IConfiguration configuration,
        ILogger<AgentController> logger)
    {
        _orchestrator = orchestrator ?? throw new ArgumentNullException(nameof(orchestrator));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _webhookToken = configuration["AGENT_WEBHOOK_TOKEN"]
            ?? throw new InvalidOperationException("AGENT_WEBHOOK_TOKEN not configured");
    }

    [HttpPost("run")]
    public async Task<IActionResult> RunAgent([FromBody] RunAgentRequest request, CancellationToken cancellationToken)
    {
        // Validate webhook token
        if (!Request.Headers.TryGetValue("Authorization", out var authHeader))
        {
            _logger.LogWarning("Missing Authorization header");
            return Unauthorized(new { error = "Missing Authorization header" });
        }

        var providedToken = authHeader.ToString().Replace("Bearer ", "");
        if (providedToken != _webhookToken)
        {
            _logger.LogWarning("Invalid webhook token");
            return Unauthorized(new { error = "Invalid token" });
        }

        try
        {
            _logger.LogInformation("Starting financial agent workflow");

            var defaultTask = @"Complete the weekly financial reconciliation:
1. Navigate to US Bank and download recent transactions (watch for MFA)
2. Navigate to Claude.ai and download invoices (watch for MFA)
3. Get Azure invoices using the API
4. Update the Excel tracker with all data
5. Run reconciliation to find unmatched expenses
6. Provide a summary of findings";

            var taskDescription = request.TaskDescription ?? defaultTask;

            var result = await _orchestrator.RunAgentAsync(taskDescription, cancellationToken);

            _logger.LogInformation("Agent workflow completed");

            return Ok(new
            {
                status = "completed",
                timestamp = DateTime.UtcNow,
                result = result
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error running agent workflow");

            return StatusCode(500, new
            {
                status = "error",
                error = ex.Message,
                timestamp = DateTime.UtcNow
            });
        }
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        return Ok(new
        {
            status = "healthy",
            timestamp = DateTime.UtcNow,
            version = "1.0.0"
        });
    }
}

public class RunAgentRequest
{
    public string? TaskDescription { get; set; }
}
