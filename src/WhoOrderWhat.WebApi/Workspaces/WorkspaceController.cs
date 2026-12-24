using WhoOrderWhat.Shared.Business;
using WhoOrderWhat.Shared.Turnstile;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Services;
using WhoOrderWhat.Shared.Workspaces.Representations;
using WhoOrderWhat.WebApi.Infrastructure;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.WebApi.Workspaces;

[ApiController]
[Route("api/workspace")]
public class WorkspaceController : ControllerBase
{
    private readonly IWorkspaceService _workspaceService;
    private readonly IExtractionGateService _extractionGateService;
    private readonly CurrentWorkspace _currentWorkspace;
    private readonly WorkspaceSettings _workspaceSettings;
    private readonly UsageSettings _usageSettings;
    private readonly TurnstileSettings _turnstileSettings;

    public WorkspaceController(
        IWorkspaceService workspaceService,
        IExtractionGateService extractionGateService,
        CurrentWorkspace currentWorkspace,
        IOptions<WorkspaceSettings> workspaceSettings,
        IOptions<UsageSettings> usageSettings,
        IOptions<TurnstileSettings> turnstileSettings)
    {
        _workspaceService = workspaceService;
        _extractionGateService = extractionGateService;
        _currentWorkspace = currentWorkspace;
        _workspaceSettings = workspaceSettings.Value;
        _usageSettings = usageSettings.Value;
        _turnstileSettings = turnstileSettings.Value;
    }

    /// <summary>Continues the visitor's workspace, or creates one filled with sample data.</summary>
    [HttpPost]
    [WorkspaceOptional]
    [EnableRateLimiting(RateLimits.CreateWorkspace)]
    public async Task<IActionResult> OpenWorkspace()
    {
        if (_currentWorkspace.WorkspaceId == Guid.Empty)
        {
            _currentWorkspace.WorkspaceId = await _workspaceService.CreateWorkspace();
            WorkspaceCookie.Write(HttpContext, _currentWorkspace.WorkspaceId, _workspaceSettings.IdleHours);
        }

        return Ok(await GetInfo());
    }

    [HttpGet]
    public async Task<IActionResult> GetWorkspace()
    {
        return Ok(await GetInfo());
    }

    /// <summary>Puts the sample data back. Extractions already used today still count.</summary>
    [HttpPost("reset")]
    [EnableRateLimiting(RateLimits.ResetWorkspace)]
    public async Task<IActionResult> ResetWorkspace()
    {
        await _workspaceService.ResetWorkspace(_currentWorkspace.WorkspaceId);
        return NoContent();
    }

    private async Task<WorkspaceInfo> GetInfo() => new()
    {
        Business = DemoBusiness.Bakery,
        ExtractionsRemaining = await _extractionGateService.GetRemaining(),
        ExtractionsPerDay = _usageSettings.WorkspacePerDay,
        IdleHours = _workspaceSettings.IdleHours,
        TurnstileSiteKey = _turnstileSettings.IsConfigured ? _turnstileSettings.SiteKey : null
    };
}
