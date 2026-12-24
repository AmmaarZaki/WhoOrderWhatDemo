using WhoOrderWhat.DataAccess.Solutions.Entities;
using WhoOrderWhat.Shared.Solutions.Models;

namespace WhoOrderWhat.DataAccess.Solutions.Mappers;

public static class SolutionEntityMapper
{
    public static SolutionEntity ToEntity(this SolutionModel model)
    {
        return new SolutionEntity
        {
            Name = model.Name,
            Price = model.Price,
            Status = model.Status,
        };
    }

    public static SolutionModel ToModel(this SolutionEntity entity)
    {
        return new SolutionModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Price = entity.Price,
            Status = entity.Status,
        };
    }
}
