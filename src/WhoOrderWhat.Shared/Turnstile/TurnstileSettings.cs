namespace WhoOrderWhat.Shared.Turnstile;

public class TurnstileSettings
{
    public string SiteKey { get; set; } = "";
    public string SecretKey { get; set; } = "";
    public bool IsConfigured => SiteKey.Length > 0 && SecretKey.Length > 0;
}
