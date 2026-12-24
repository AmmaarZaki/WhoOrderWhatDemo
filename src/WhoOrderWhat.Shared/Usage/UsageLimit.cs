namespace WhoOrderWhat.Shared.Usage;

/// <summary>One counter and the most it may reach in a day.</summary>
public sealed record UsageLimit(string Scope, int PerDay, string ReachedMessage);
