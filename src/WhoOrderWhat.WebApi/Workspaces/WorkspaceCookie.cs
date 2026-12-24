namespace WhoOrderWhat.WebApi.Workspaces;

/// <summary>The random workspace id is the visitor's only credential, so scripts and other sites never see it.</summary>
public static class WorkspaceCookie
{
    private const string Name = "wow_workspace";

    public static Guid? Read(HttpRequest request) =>
        Guid.TryParse(request.Cookies[Name], out var id) ? id : null;

    public static void Write(HttpContext context, Guid id, int idleHours) =>
        context.Response.Cookies.Append(Name, id.ToString(), new CookieOptions
        {
            HttpOnly = true,
            Secure = context.Request.IsHttps,
            SameSite = SameSiteMode.Lax,
            Path = "/api",
            IsEssential = true,
            MaxAge = TimeSpan.FromHours(idleHours)
        });
}
