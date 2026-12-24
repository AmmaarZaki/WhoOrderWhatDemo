using System.Threading.RateLimiting;
using WhoOrderWhat.Shared.Workspaces.Interfaces;

namespace WhoOrderWhat.WebApi.Infrastructure;

/// <summary>Short-term limits per IP address. The daily AI caps live in the database instead.</summary>
public static class RateLimits
{
    public const string CreateWorkspace = "create-workspace";
    public const string ResetWorkspace = "reset-workspace";

    public static IServiceCollection AddDemoRateLimits(this IServiceCollection services)
    {
        return services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
                context.Request.Path.StartsWithSegments("/api")
                    ? PerAddress(context, permits: 120)
                    : RateLimitPartition.GetNoLimiter("static"));

            // Returning visitors only reopen what they have, so an office sharing one address is not locked out.
            options.AddPolicy(CreateWorkspace, context =>
                context.RequestServices.GetRequiredService<ICurrentWorkspace>().WorkspaceId != Guid.Empty
                    ? RateLimitPartition.GetNoLimiter("returning")
                    : PerAddress(context, permits: 15));

            options.AddPolicy(ResetWorkspace, context => PerAddress(context, permits: 15));

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(
                    new { title = "Too many requests", detail = "Too many requests. Please wait a minute and try again." },
                    token);
            };
        });
    }

    private static RateLimitPartition<string> PerAddress(HttpContext context, int permits) =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = permits,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0
            });
}
