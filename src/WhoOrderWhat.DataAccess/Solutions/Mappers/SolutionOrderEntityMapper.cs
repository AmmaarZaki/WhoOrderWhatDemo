using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.Shared.Solutions.Models;

namespace WhoOrderWhat.DataAccess.Solutions.Mappers;

public static class SolutionOrderEntityMapper
{
    public static SolutionOrderEntity ToEntity(this SolutionOrderModel model)
    {
        return new SolutionOrderEntity
        {
            SolutionId = model.Id,
            PriceAtOrderCreation = model.PriceAtOrderCreation,
            DeliveryDate = model.DeliveryDate
        };
    }

    public static SolutionOrderModel ToModel(this SolutionOrderEntity entity)
    {
        return new SolutionOrderModel
        {
            Id = entity.SolutionId,
            Name = entity.Solution.Name,
            Price = entity.Solution.Price,
            Status = entity.Solution.Status,
            PriceAtOrderCreation = entity.PriceAtOrderCreation,
            DeliveryDate = entity.DeliveryDate
        };
    }
}
