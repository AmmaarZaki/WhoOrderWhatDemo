using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Mappers;
using WhoOrderWhat.Shared.Solutions.Requests;
using Microsoft.AspNetCore.Mvc;

namespace WhoOrderWhat.WebApi.Solutions;

[ApiController]
[Route("api/solutions")]
public class SolutionController : ControllerBase
{
    private readonly ISolutionService _solutionService;

    public SolutionController(ISolutionService solutionService)
    {
        _solutionService = solutionService;
    }
    
    [HttpPost("create")]
    public async Task<IActionResult> CreateSolution([FromBody] CreateSolutionRequest request)
    {
        await _solutionService.CreateSolution(request.ToCreateModel());
        return NoContent();
    }
    
    [HttpGet]
    public async Task<IActionResult> GetSolutions()
    {
        return Ok(await _solutionService.GetSolutions());
    }
    
    [HttpPatch("{id:guid}/update")]
    public async Task<IActionResult> UpdateSolution([FromRoute] Guid id, [FromBody] UpdateSolutionRequest request)
    {
        await _solutionService.UpdateSolution(id, request.ToUpdateModel());
        return NoContent();
    }
    
    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> UpdateSolutionStatus([FromRoute] Guid id, [FromBody] SolutionStatus status)
    {
        if (!Enum.IsDefined(status))
        {
            return BadRequest($"'{(int)status}' is not a valid service status.");
        }

        await _solutionService.UpdateSolutionStatus(id, status);
        return NoContent();
    }
}
