namespace WhoOrderWhat.Shared.Ollama;

public class OllamaSettings
{
    public string BaseUrl { get; set; } = "http://localhost:11434/";

    /// <summary>
    /// Tag of the model used for extraction. Extraction is schema-constrained parsing rather
    /// than open generation, so smaller models trade little accuracy for a lot of speed —
    /// verify any change against the WhoOrderWhat.OllamaEvalTests suite before shipping it.
    /// </summary>
    public string Model { get; set; } = "qwen3:8b";

    /// <summary>
    /// How long Ollama keeps the model in memory after a request. Ollama's own default is 5
    /// minutes, which makes the first extraction after an idle gap pay a full reload (~16s for
    /// an 8B model). Use "-1" to keep it resident indefinitely.
    /// </summary>
    public string KeepAlive { get; set; } = "30m";

    /// <summary>
    /// Upper bound on generated tokens. The JSON schema already stops generation normally;
    /// this only caps a pathological run, which on CPU would otherwise block the request
    /// for minutes. Large orders need a few hundred tokens, so keep plenty of headroom.
    /// </summary>
    public int NumPredict { get; set; } = 1024;
}
