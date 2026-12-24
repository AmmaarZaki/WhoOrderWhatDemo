using WhoOrderWhat.Shared.Business;

namespace WhoOrderWhat.Shared.Workspaces.Representations;

public class WorkspaceInfo
{
    public required DemoBusiness Business { get; set; }
    public int ExtractionsRemaining { get; set; }
    public int ExtractionsPerDay { get; set; }
    public int IdleHours { get; set; }

    /// <summary>Public Turnstile key, or null when the bot check is switched off (local development).</summary>
    public string? TurnstileSiteKey { get; set; }
}
