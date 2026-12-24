using WhoOrderWhat.Shared.Helpers;
using WhoOrderWhat.Shared.Ollama.Qwen3.Models.Extracted;
using WhoOrderWhat.Shared.Ollama.Qwen3.Representations;

namespace WhoOrderWhat.Shared.Ollama.Qwen3.Mappers;

public static class ExtractedOrderMapper
{
    public static ExtractedOrder ToRepresentation(this ExtractedOrderModel model, DateTime today)
    {
        return new ExtractedOrder
        {
            CustomerName = model.CustomerName,
            Products = model.Products.Select(x => x.ToRepresentation(today)).ToList(),
            Solutions = model.Solutions.Select(x => x.ToRepresentation(today)).ToList(),
            Note = model.Note
        };
    }

    public static ExtractedSolution ToRepresentation(this ExtractedSolutionModel model, DateTime today)
    {
        return new ExtractedSolution
        {
            SolutionName = model.SolutionName,
            DeliveryDate = ResolveDeliveryDateTime(model, today)
        };
    }

    private static DateTime? ResolveDeliveryDateTime(ExtractedSolutionModel model, DateTime today)
    {
        var date = model.DeliveryDate == null ? null : DateResolver.ResolveRelativeDate(model.DeliveryDate, today);
        if (date == null)
            return null;

        var time = model.DeliveryTime == null ? null : TimeResolver.ResolveTime(model.DeliveryTime);
        if (time == null)
            return date;

        // Unspecified kind: "9 am" means 9 am on the customer's clock, so the value must not
        // be serialized as UTC and shifted when the browser converts it to local time.
        return DateTime.SpecifyKind(date.Value.Date.Add(time.Value), DateTimeKind.Unspecified);
    }
}
