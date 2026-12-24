namespace WhoOrderWhat.OllamaEvalTests.Infrastructure;

/// <summary>
/// Detects once per test run whether the local Ollama instance (and the qwen3:8b model)
/// is reachable, so eval tests skip instead of fail on machines without it.
/// </summary>
internal static class OllamaAvailability
{
    internal const string BaseUrl = "http://localhost:11434/";

    /// <summary>
    /// Model under evaluation. Override with WHOORDERWHAT_EVAL_MODEL to score a candidate model
    /// against this suite before switching OllamaApi:Model over to it.
    /// </summary>
    internal static readonly string Model = Environment.GetEnvironmentVariable("WHOORDERWHAT_EVAL_MODEL") ?? "qwen3:8b";

    /// <summary>When set, the suite scores the hosted model used in production instead of local Ollama.</summary>
    internal static readonly string? OpenRouterKey = Environment.GetEnvironmentVariable("OPENROUTER_API_KEY");

    private static readonly Lazy<string?> LazySkipReason = new(DetectSkipReason);

    /// <summary>Null when Ollama and the model are available; otherwise the skip reason.</summary>
    public static string? SkipReason => LazySkipReason.Value;

    private static string? DetectSkipReason()
    {
        if (!string.IsNullOrEmpty(OpenRouterKey))
            return null;

        try
        {
            using var client = new HttpClient
            {
                BaseAddress = new Uri(BaseUrl),
                Timeout = TimeSpan.FromSeconds(3)
            };

            var tags = client.GetStringAsync("api/tags").GetAwaiter().GetResult();

            return tags.Contains($"\"{Model}\"")
                ? null
                : $"Model '{Model}' is not installed in the local Ollama instance.";
        }
        catch
        {
            return $"Ollama is not reachable on {BaseUrl}.";
        }
    }
}

/// <summary>A fact that runs only when an AI model is available: local Ollama, or OpenRouter with a key.</summary>
public sealed class OllamaFactAttribute : FactAttribute
{
    public OllamaFactAttribute()
    {
        Skip = OllamaAvailability.SkipReason;
    }
}
