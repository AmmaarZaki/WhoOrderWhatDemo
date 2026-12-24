using System.Net.Http.Json;
using WhoOrderWhat.Client.Extraction;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Chat;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Orders.Models;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Client.Ollama.Qwen3.Clients;

/// <summary>Runs extraction on a local Ollama instance. Used in development.</summary>
public class OllamaClient : IExtractionClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaSettings _settings;

    public OllamaClient(HttpClient httpClient, IOptions<OllamaSettings> settings)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
    }

    public async Task<ExtractedOrderModel> ExtractOrder(ExtractOrderModel model)
    {
        var requestBody = new
        {
            model = _settings.Model,
            stream = false,
            think = false,
            keep_alive = _settings.KeepAlive,
            options = new { temperature = 0, num_predict = _settings.NumPredict },
            messages = ExtractionPrompt.MessagesFor(model),
            format = ExtractionPrompt.Schema
        };

        ChatResponseModel? reply;
        try
        {
            var response = await _httpClient.PostAsJsonAsync("api/chat", requestBody);
            response.EnsureSuccessStatusCode();
            reply = await response.Content.ReadFromJsonAsync<ChatResponseModel>();
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new ServiceUnavailableException(
                "The AI is unavailable right now. You can still add orders by hand.", exception);
        }

        return ExtractionPrompt.ParseReply(reply?.Message?.Content);
    }
}
