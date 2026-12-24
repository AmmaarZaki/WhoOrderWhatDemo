using WhoOrderWhat.Shared.Time;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.Shared.Solutions.Representation;
using WhoOrderWhat.Shared.Solutions.Requests;

namespace WhoOrderWhat.Shared.Solutions.Mappers;

public static class SolutionOrderMapper
{
    public static SolutionOrderModel ToModel(this SolutionOrderRequest request)
    {
        return new SolutionOrderModel
        {
            Id = request.Id,
            Name = request.Name,
            Price = request.Price,
            Status = request.Status,

            PriceAtOrderCreation = request.Price,
            DeliveryDate = request.DeliveryDate.AsUtc()
        };
    }

    public static SolutionOrder ToRepresentation(this SolutionOrderModel model)
    {
        return new SolutionOrder
        {
            Id = model.Id,
            Name = model.Name,
            Price = model.Price,
            Status = model.Status,

            PriceAtOrderCreation = model.PriceAtOrderCreation,
            DeliveryDate = model.DeliveryDate
        };
    }
}
