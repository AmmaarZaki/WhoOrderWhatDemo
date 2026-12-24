using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Interfaces.Repositories;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Mappers;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.Shared.Solutions.Representation;

namespace WhoOrderWhat.Service.Solutions;

public class SolutionService : ISolutionService
{
    private readonly ISolutionRepository _solutionRepository;

    public SolutionService(ISolutionRepository solutionRepository)
    {
        _solutionRepository = solutionRepository;
    }

    public async Task<List<Solution>> GetSolutions()
    {
        var solutions = await _solutionRepository.GetSolutions();
        return solutions.Select(x => x.ToRepresentation()).ToList();
    }

    public async Task<Solution> GetSolution(Guid id)
    {
        return (await _solutionRepository.GetSolution(id)).ToRepresentation();
    }

    public async Task<Guid> CreateSolution(SolutionModel model)
    {
        return await _solutionRepository.CreateSolution(model);
    }

    public async Task UpdateSolution(Guid id, SolutionModel model)
    {
        await _solutionRepository.UpdateSolution(id, model);
    }

    public async Task UpdateSolutionStatus(Guid id, SolutionStatus status)
    {
        await _solutionRepository.UpdateSolutionStatus(id, status);
    }

    public async Task<bool> SolutionExists(Guid id)
    {
        return await _solutionRepository.SolutionExists(id);
    }
}
