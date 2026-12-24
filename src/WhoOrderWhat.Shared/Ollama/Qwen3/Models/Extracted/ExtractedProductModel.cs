using System.Text.Json.Serialization;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;

public class ExtractedProductModel
{
    [JsonPropertyName("product_name")]
    public required string ProductName { get; set; }
    [JsonPropertyName("quantity")]
    public int? Quantity { get; set; }
    [JsonPropertyName("delivery_date")]
    public string? DeliveryDate { get; set; }
}
