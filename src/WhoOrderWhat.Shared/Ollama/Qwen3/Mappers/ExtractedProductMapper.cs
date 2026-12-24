using WhoOrderWhat.Shared.Helpers;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Ollama.Qwen3.Representations;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Mappers;

public static class ExtractedProductMapper
{
    public static ExtractedProduct ToRepresentation(this ExtractedProductModel model, DateTime today)
    {
            return new ExtractedProduct
            {
                ProductName = model.ProductName,
                Quantity = model.Quantity,
                DeliveryDate = model.DeliveryDate == null ? null : DateResolver.ResolveRelativeDate(model.DeliveryDate, today)
            };
    }
}
