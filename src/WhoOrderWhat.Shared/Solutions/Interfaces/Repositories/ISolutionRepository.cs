using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Models;

namespace WhoOrderWhat.Shared.Solutions.Interfaces.Repositories;

public interface ISolutionRepository
{
    Task<Guid> CreateSolution(SolutionModel solution);
    Task<bool> SolutionExists(Guid id);
    Task<List<SolutionModel>> GetSolutions();
    Task<SolutionModel> GetSolution(Guid id);
    Task UpdateSolution(Guid id, SolutionModel model);
    Task UpdateSolutionStatus(Guid id, SolutionStatus status);
}
