using System.Text.Json.Serialization;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Models.Chat;

public class ChatResponseModel
{
    [JsonPropertyName("model")]
    public string? Model { get; set; }
    [JsonPropertyName("created_at")]
    public DateTime CreatedAt { get; set; }
    [JsonPropertyName("message")]
    public ChatMessageModel? Message { get; set; }
    [JsonPropertyName("done")]
    public bool Done { get; set; }
}
