namespace WhoOrderWhat.Shared.Extraction;

/// <summary>Hosted Qwen3, used in production. See docs/adr/0002.</summary>
public class OpenRouterSettings
{
    public string BaseUrl { get; set; } = "https://openrouter.ai/api/v1/";
    public string Model { get; set; } = "qwen/qwen3-14b";
    public string ApiKey { get; set; } = "";

    /// <summary>Caps the reply, and so the cost, of a single extraction.</summary>
    public int MaxTokens { get; set; } = 1024;
}
