using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Orders.Models;

namespace WhoOrderWhat.Shared.Extraction.Interfaces;

public interface IExtractionClient
{
    Task<ExtractedOrderModel> ExtractOrder(ExtractOrderModel model);
}
