using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.Shared.Solutions.Representation;

namespace WhoOrderWhat.Shared.Solutions.Interfaces.Services;

public interface ISolutionService
{
    Task<List<Solution>> GetSolutions();
    Task<Solution> GetSolution(Guid id);
    Task<Guid> CreateSolution(SolutionModel model);
    Task UpdateSolution(Guid id, SolutionModel model);
    Task UpdateSolutionStatus(Guid id, SolutionStatus status);
    Task<bool> SolutionExists(Guid id);
}
