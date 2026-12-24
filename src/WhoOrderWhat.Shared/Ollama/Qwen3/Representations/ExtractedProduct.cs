namespace WhoOrderWhat.Shared.Ollama.Qwen3.Representations;

public class ExtractedProduct
{
    public required string ProductName { get; set; }
    public int? Quantity { get; set; }
    public DateTime? DeliveryDate { get; set; }
}
