using WhoOrderWhat.Shared.Usage.Interfaces;
using Microsoft.AspNetCore.Mvc.Filters;

namespace WhoOrderWhat.WebApi.Infrastructure;

/// <summary>Runs the bot check and daily caps before an action that spends AI credit.</summary>
public class ExtractionGateFilter : IAsyncActionFilter
{
    private readonly IExtractionGateService _extractionGateService;

    public ExtractionGateFilter(IExtractionGateService extractionGateService)
    {
        _extractionGateService = extractionGateService;
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var http = context.HttpContext;
        await _extractionGateService.Admit(http.Request.Headers["X-Turnstile-Token"], http.Connection.RemoteIpAddress);
        await next();
    }
}
