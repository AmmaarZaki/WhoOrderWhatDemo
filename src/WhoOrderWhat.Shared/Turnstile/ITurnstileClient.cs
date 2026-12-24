namespace WhoOrderWhat.Shared.Turnstile;

public interface ITurnstileClient
{
    Task<bool> Verify(string? token, string? remoteIp);
}
