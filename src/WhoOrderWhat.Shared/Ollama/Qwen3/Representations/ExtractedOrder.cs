namespace WhoOrderWhat.Shared.Ollama.Qwen3.Representations;

public class ExtractedOrder
{
    public string? CustomerName { get; set; }
    public List<ExtractedProduct> Products { get; set; } = [];
    public List<ExtractedSolution> Solutions { get; set; } = [];
    public string? Note { get; set; }
}
