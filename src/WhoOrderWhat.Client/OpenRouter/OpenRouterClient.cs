using System.Net.Http.Json;
using System.Text.Json.Serialization;
using WhoOrderWhat.Client.Extraction;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Extraction;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Orders.Models;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Client.OpenRouter;

/// <summary>Runs extraction on hosted Qwen3. Used in production, where there is no GPU.</summary>
public class OpenRouterClient : IExtractionClient
{
    private readonly HttpClient _httpClient;
    private readonly OpenRouterSettings _settings;

    public OpenRouterClient(HttpClient httpClient, IOptions<OpenRouterSettings> settings)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
    }

    public async Task<ExtractedOrderModel> ExtractOrder(ExtractOrderModel model)
    {
        var requestBody = new
        {
            model = _settings.Model,
            temperature = 0,
            max_tokens = _settings.MaxTokens,
            reasoning = new { enabled = false },
            // Only use hosts that enforce the schema rather than ignore it.
            provider = new { require_parameters = true },
            messages = ExtractionPrompt.MessagesFor(model),
            response_format = new
            {
                type = "json_schema",
                json_schema = new { name = "extracted_order", strict = true, schema = ExtractionPrompt.Schema }
            }
        };

        CompletionResponse? reply;
        try
        {
            var response = await _httpClient.PostAsJsonAsync("chat/completions", requestBody);
            response.EnsureSuccessStatusCode();
            reply = await response.Content.ReadFromJsonAsync<CompletionResponse>();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            // Includes 402, which is what running out of prepaid credit looks like.
            throw new ServiceUnavailableException(
                "The AI is unavailable right now. You can still add orders by hand.", exception);
        }

        return ExtractionPrompt.ParseReply(reply?.Choices?.FirstOrDefault()?.Message?.Content);
    }

    private sealed record CompletionResponse([property: JsonPropertyName("choices")] List<Choice>? Choices);
    private sealed record Choice([property: JsonPropertyName("message")] Message? Message);
    private sealed record Message([property: JsonPropertyName("content")] string? Content);
}
