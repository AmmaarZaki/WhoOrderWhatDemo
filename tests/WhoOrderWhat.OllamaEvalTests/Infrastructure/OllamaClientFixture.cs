using System.Net.Http.Headers;
using WhoOrderWhat.Client.Ollama.Qwen3.Clients;
using WhoOrderWhat.Client.OpenRouter;
using WhoOrderWhat.Shared.Extraction;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.OllamaEvalTests.Infrastructure;

/// <summary>
/// Shares one production client across all eval tests, configured exactly like
/// the WebApi registration (same base URL and generous timeout for model loading).
/// </summary>
public sealed class OllamaClientFixture : IDisposable
{
    private readonly HttpClient _httpClient;

    public IExtractionClient Client { get; }

    public OllamaClientFixture()
    {
        if (!string.IsNullOrEmpty(OllamaAvailability.OpenRouterKey))
        {
            var settings = new OpenRouterSettings();
            _httpClient = new HttpClient { BaseAddress = new Uri(settings.BaseUrl), Timeout = TimeSpan.FromSeconds(60) };
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", OllamaAvailability.OpenRouterKey);
            Client = new OpenRouterClient(_httpClient, Options.Create(settings));
            return;
        }

        _httpClient = new HttpClient
        {
            BaseAddress = new Uri(OllamaAvailability.BaseUrl),
            Timeout = TimeSpan.FromMinutes(10)
        };
        Client = new OllamaClient(_httpClient, Options.Create(new OllamaSettings
        {
            BaseUrl = OllamaAvailability.BaseUrl,
            Model = OllamaAvailability.Model,
            // Hold the model across the whole suite; a reload per test would dominate the runtime.
            KeepAlive = "30m"
        }));
    }

    public void Dispose()
    {
        _httpClient.Dispose();
    }
}
