using System.Text.Json.Serialization;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;

public class ExtractedOrderModel
{
    [JsonPropertyName("customer_name")]
    public string? CustomerName { get; set; }
    [JsonPropertyName("products")]
    public List<ExtractedProductModel> Products { get; set; } = [];
    [JsonPropertyName("solutions")]
    public List<ExtractedSolutionModel> Solutions { get; set; } = [];
    [JsonPropertyName("note")]
    public string? Note { get; set; }
}
