using System.Text.Json.Serialization;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;

public class ExtractedSolutionModel
{
    [JsonPropertyName("solution_name")]
    public required string SolutionName { get; set; }
    [JsonPropertyName("delivery_date")]
    public string? DeliveryDate { get; set; }
    [JsonPropertyName("delivery_time")]
    public string? DeliveryTime { get; set; }
}
