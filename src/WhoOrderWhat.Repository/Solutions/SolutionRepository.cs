using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Solutions.Mappers;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Interfaces.Repositories;
using WhoOrderWhat.Shared.Solutions.Models;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.Repository.Solutions;

public class SolutionRepository : ISolutionRepository
{
    private readonly AppDbContext _appDbContext;

    public SolutionRepository(AppDbContext appDbContext)
    {
        _appDbContext = appDbContext;
    }

    public async Task<Guid> CreateSolution(SolutionModel model)
    {
        var solutionEntity = model.ToEntity();
        await _appDbContext.Solutions.AddAsync(solutionEntity);
        await _appDbContext.SaveChangesAsync();
        return solutionEntity.Id;
    }

    public async Task<bool> SolutionExists(Guid id)
    {
        return await _appDbContext.Solutions.AnyAsync(x => x.Id == id);
    }

    public async Task<List<SolutionModel>> GetSolutions()
    {
        var solutionEntities = await _appDbContext.Solutions
            .AsNoTracking()
            .ToListAsync();

        return solutionEntities.Select(x => x.ToModel()).ToList();
    }

    public async Task<SolutionModel> GetSolution(Guid id)
    {
        var solutionEntity = await _appDbContext.Solutions.FirstOrDefaultAsync(x => x.Id == id);

        return solutionEntity is null
            ? throw new NotFoundException($"Solution '{id}' was not found.")
            : solutionEntity.ToModel();
    }

    public async Task UpdateSolution(Guid id, SolutionModel model)
    {
        var solutionEntity = await _appDbContext.Solutions.FirstOrDefaultAsync(x => x.Id == id);

        if (solutionEntity is null)
        {
            throw new NotFoundException($"Solution '{id}' was not found.");
        }

        solutionEntity.Name = model.Name;
        solutionEntity.Price = model.Price;

        await _appDbContext.SaveChangesAsync();
    }

    public async Task UpdateSolutionStatus(Guid id, SolutionStatus status)
    {
        var solutionEntity = await _appDbContext.Solutions.FirstOrDefaultAsync(x => x.Id == id);

        if (solutionEntity is null)
        {
            throw new NotFoundException($"Solution '{id}' was not found.");
        }

        solutionEntity.Status = status;

        await _appDbContext.SaveChangesAsync();
    }
}
