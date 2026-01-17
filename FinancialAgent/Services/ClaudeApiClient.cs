using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using FinancialAgent.Models;

namespace FinancialAgent.Services;

public class ClaudeApiClient
{
    private readonly HttpClient _httpClient;
    private readonly string _apiKey;
    private readonly ILogger<ClaudeApiClient> _logger;
    private const string CLAUDE_API_URL = "https://api.anthropic.com/v1/messages";
    private const string CLAUDE_VERSION = "2023-06-01";

    public ClaudeApiClient(string apiKey, ILogger<ClaudeApiClient> logger)
    {
        _apiKey = apiKey ?? throw new ArgumentNullException(nameof(apiKey));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("x-api-key", _apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", CLAUDE_VERSION);
    }

    public async Task<ClaudeMessageResponse> SendMessageAsync(ClaudeMessageRequest request, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = JsonSerializer.Serialize(request, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            });

            _logger.LogInformation("Sending request to Claude API");
            _logger.LogDebug("Request: {Json}", json);

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(CLAUDE_API_URL, content, cancellationToken);

            var responseBody = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError("Claude API error: {StatusCode} - {Response}", response.StatusCode, responseBody);
                throw new HttpRequestException($"Claude API returned {response.StatusCode}: {responseBody}");
            }

            _logger.LogDebug("Response: {ResponseBody}", responseBody);

            var claudeResponse = JsonSerializer.Deserialize<ClaudeMessageResponse>(responseBody)
                ?? throw new InvalidOperationException("Failed to deserialize Claude response");

            _logger.LogInformation("Claude response received. Stop reason: {StopReason}, Tokens: {InputTokens}/{OutputTokens}",
                claudeResponse.StopReason,
                claudeResponse.Usage?.InputTokens,
                claudeResponse.Usage?.OutputTokens);

            return claudeResponse;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error communicating with Claude API");
            throw;
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
