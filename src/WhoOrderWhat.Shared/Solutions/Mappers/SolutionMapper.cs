using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.Shared.Solutions.Representation;
using WhoOrderWhat.Shared.Solutions.Requests;

namespace WhoOrderWhat.Shared.Solutions.Mappers;

public static class SolutionMapper
{
    public static Solution ToRepresentation(this SolutionModel solution)
    {
        return new Solution
        {
            Id = solution.Id,
            Name = solution.Name,
            Price = solution.Price,
            Status = solution.Status
        };
    }

    public static SolutionModel ToCreateModel(this CreateSolutionRequest request)
    {
        return new SolutionModel
        {
            Name = request.Name,
            Price = request.Price,
            Status = request.Status
        };
    }

    public static SolutionModel ToUpdateModel(this UpdateSolutionRequest request)
    {
        return new SolutionModel
        {
            Name = request.Name,
            Price = request.Price,
            Status = request.Status
        };
    }
}
