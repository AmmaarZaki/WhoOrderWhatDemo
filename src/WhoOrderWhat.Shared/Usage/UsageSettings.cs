namespace WhoOrderWhat.Shared.Usage;

/// <summary>Daily extraction caps. Counted in UTC days.</summary>
public class UsageSettings
{
    public int SitePerDay { get; set; } = 300;
    public int WorkspacePerDay { get; set; } = 10;
    public int IpPerDay { get; set; } = 20;

    /// <summary>Secret mixed into the IP hash, so stored values cannot be turned back into addresses.</summary>
    public string IpHashKey { get; set; } = "";
}
