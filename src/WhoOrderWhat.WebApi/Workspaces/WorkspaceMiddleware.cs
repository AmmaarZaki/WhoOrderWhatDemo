using WhoOrderWhat.Shared.Workspaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.WebApi.Workspaces;

/// <summary>Marks an endpoint that works before the visitor has a workspace.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class WorkspaceOptionalAttribute : Attribute;

/// <summary>Resolves the visitor's workspace for every API call, and refuses calls without a live one.</summary>
public class WorkspaceMiddleware
{
    private readonly RequestDelegate _next;

    public WorkspaceMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(
        HttpContext context,
        IWorkspaceService workspaceService,
        CurrentWorkspace currentWorkspace,
        IOptions<WorkspaceSettings> settings)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint is null || !context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        if (WorkspaceCookie.Read(context.Request) is { } id && await workspaceService.IsActive(id))
        {
            currentWorkspace.WorkspaceId = id;
            // Renewed on use, so the cookie lasts as long as the workspace does.
            WorkspaceCookie.Write(context, id, settings.Value.IdleHours);
        }
        else if (endpoint.Metadata.GetMetadata<WorkspaceOptionalAttribute>() is null)
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            await context.Response.WriteAsJsonAsync(new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "No workspace",
                Detail = "Your demo workspace has expired. Refresh the page, or call POST /api/workspace, to get a new one."
            });
            return;
        }

        await _next(context);
    }
}
