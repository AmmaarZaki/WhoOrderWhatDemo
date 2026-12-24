using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Repositories;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Services;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Service.Workspaces;

public class WorkspaceService : IWorkspaceService
{
    private readonly IWorkspaceRepository _workspaceRepository;
    private readonly IExtractionUsageRepository _usageRepository;
    private readonly WorkspaceSettings _settings;

    public WorkspaceService(
        IWorkspaceRepository workspaceRepository,
        IExtractionUsageRepository usageRepository,
        IOptions<WorkspaceSettings> settings)
    {
        _workspaceRepository = workspaceRepository;
        _usageRepository = usageRepository;
        _settings = settings.Value;
    }

    public Task<bool> IsActive(Guid id) => _workspaceRepository.Touch(id);

    public async Task<Guid> CreateWorkspace()
    {
        if (await _workspaceRepository.CountWorkspaces() >= _settings.MaxWorkspaces)
        {
            throw new ServiceUnavailableException("The demo is very busy right now. Please try again later.");
        }

        return await _workspaceRepository.CreateSeededWorkspace();
    }

    public Task ResetWorkspace(Guid id) => _workspaceRepository.ResetWorkspace(id);

    public async Task<int> PurgeExpiredWorkspaces()
    {
        var now = DateTime.UtcNow;
        await _usageRepository.PurgeBefore(DateOnly.FromDateTime(now).AddDays(-7));
        return await _workspaceRepository.PurgeIdleSince(now.AddHours(-_settings.IdleHours));
    }
}
