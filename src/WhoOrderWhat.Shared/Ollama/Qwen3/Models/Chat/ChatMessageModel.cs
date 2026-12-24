using System.Text.Json.Serialization;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Models.Chat;

public class ChatMessageModel
{
    [JsonPropertyName("role")]
    public string? Role { get; set; }
    [JsonPropertyName("content")]
    public string? Content { get; set; }
    [JsonPropertyName("thinking")]
    public string? Thinking { get; set; }
}
