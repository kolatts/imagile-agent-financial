using System.Text.Json;
using FinancialAgent.Models;

namespace FinancialAgent.Services;

public class AgentOrchestrator
{
    private readonly ClaudeApiClient _claudeClient;
    private readonly ToolExecutor _toolExecutor;
    private readonly ILogger<AgentOrchestrator> _logger;
    private const int MAX_ITERATIONS = 25; // Prevent infinite loops

    public AgentOrchestrator(
        ClaudeApiClient claudeClient,
        ToolExecutor toolExecutor,
        ILogger<AgentOrchestrator> logger)
    {
        _claudeClient = claudeClient ?? throw new ArgumentNullException(nameof(claudeClient));
        _toolExecutor = toolExecutor ?? throw new ArgumentNullException(nameof(toolExecutor));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> RunAgentAsync(string taskDescription, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting agent with task: {Task}", taskDescription);

        var systemPrompt = @"You are a financial automation agent. Your task is to:
1. Log into US Bank and download recent bank statements (watch for MFA prompts - use wait_for_user_input tool)
2. Log into Claude.ai and download invoices
3. Retrieve Azure invoices using the API
4. Update the Excel expense tracker with all transactions and invoices
5. Run reconciliation to find unmatched transactions

You have access to browser automation tools (Playwright in headed mode - user can see the browser),
Azure API tools, and Excel tools. The browser will be visible so the user can enter MFA codes when needed.

IMPORTANT: When you encounter MFA or CAPTCHA, use the wait_for_user_input tool to pause and let the user complete it.
Be systematic and careful with financial data. Always verify you're on the correct page before entering credentials.";

        var messages = new List<ClaudeMessage>
        {
            new ClaudeMessage
            {
                Role = "user",
                Content = taskDescription
            }
        };

        var iteration = 0;
        string? finalResponse = null;

        while (iteration < MAX_ITERATIONS)
        {
            iteration++;
            _logger.LogInformation("Agent iteration {Iteration}/{Max}", iteration, MAX_ITERATIONS);

            var request = new ClaudeMessageRequest
            {
                Model = "claude-sonnet-4-5-20250929",
                MaxTokens = 4096,
                Messages = messages,
                Tools = ToolDefinitions.GetAllTools(),
                System = systemPrompt
            };

            var response = await _claudeClient.SendMessageAsync(request, cancellationToken);

            // Add assistant's response to conversation history
            messages.Add(new ClaudeMessage
            {
                Role = "assistant",
                Content = response.Content
            });

            // Check if we're done
            if (response.StopReason == "end_turn")
            {
                // Extract final text response
                var textBlocks = response.Content.Where(c => c.Type == "text").ToList();
                finalResponse = string.Join("\n", textBlocks.Select(b => b.Text));
                _logger.LogInformation("Agent completed successfully");
                break;
            }

            // Process tool uses
            var toolUses = response.Content.Where(c => c.Type == "tool_use").ToList();
            if (!toolUses.Any())
            {
                _logger.LogWarning("No tool uses found but stop_reason is {StopReason}", response.StopReason);
                break;
            }

            _logger.LogInformation("Processing {Count} tool uses", toolUses.Count);

            // Execute tools and collect results
            var toolResultBlocks = new List<ContentBlock>();
            foreach (var toolUse in toolUses)
            {
                try
                {
                    _logger.LogInformation("Executing tool: {ToolName}", toolUse.Name);

                    var result = await _toolExecutor.ExecuteToolAsync(
                        toolUse.Name!,
                        toolUse.Input!,
                        cancellationToken);

                    toolResultBlocks.Add(new ContentBlock
                    {
                        Type = "tool_result",
                        ToolUseId = toolUse.Id,
                        Content = result
                    });

                    _logger.LogInformation("Tool {ToolName} executed successfully", toolUse.Name);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error executing tool {ToolName}", toolUse.Name);

                    toolResultBlocks.Add(new ContentBlock
                    {
                        Type = "tool_result",
                        ToolUseId = toolUse.Id,
                        Content = $"Error: {ex.Message}"
                    });
                }
            }

            // Send tool results back to Claude
            messages.Add(new ClaudeMessage
            {
                Role = "user",
                Content = toolResultBlocks
            });
        }

        if (iteration >= MAX_ITERATIONS)
        {
            _logger.LogWarning("Agent reached maximum iterations ({Max})", MAX_ITERATIONS);
            return "Task incomplete: Reached maximum iterations. Check logs for details.";
        }

        return finalResponse ?? "Task completed, but no final response generated.";
    }
}
