namespace WhoOrderWhat.Shared.Extraction;

public enum ExtractionProvider
{
    Ollama,
    OpenRouter
}

public class ExtractionSettings
{
    public ExtractionProvider Provider { get; set; } = ExtractionProvider.Ollama;
}
