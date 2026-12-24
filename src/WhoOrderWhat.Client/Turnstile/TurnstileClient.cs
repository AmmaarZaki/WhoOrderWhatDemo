using System.Net.Http.Json;
using System.Text.Json.Serialization;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Turnstile;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Client.Turnstile;

/// <summary>Checks a Cloudflare Turnstile token. Each token is valid once.</summary>
public class TurnstileClient : ITurnstileClient
{
    private readonly HttpClient _httpClient;
    private readonly TurnstileSettings _settings;

    public TurnstileClient(HttpClient httpClient, IOptions<TurnstileSettings> settings)
    {
        _httpClient = httpClient;
        _settings = settings.Value;
    }

    public async Task<bool> Verify(string? token, string? remoteIp)
    {
        // Startup refuses to run without keys in production, so this only applies to development.
        if (!_settings.IsConfigured)
            return true;

        if (string.IsNullOrWhiteSpace(token))
            return false;

        try
        {
            var response = await _httpClient.PostAsJsonAsync(
                "turnstile/v0/siteverify",
                new { secret = _settings.SecretKey, response = token, remoteip = remoteIp });
            var result = await response.Content.ReadFromJsonAsync<VerifyResponse>();
            return result?.Success == true;
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            throw new ServiceUnavailableException("The bot check is unavailable right now. Please try again shortly.", exception);
        }
    }

    private sealed record VerifyResponse([property: JsonPropertyName("success")] bool Success);
}
