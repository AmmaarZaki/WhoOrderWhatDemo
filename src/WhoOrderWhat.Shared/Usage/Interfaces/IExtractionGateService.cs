using System.Net;

namespace WhoOrderWhat.Shared.Usage.Interfaces;

/// <summary>Decides whether a visitor may spend one AI extraction.</summary>
public interface IExtractionGateService
{
    Task Admit(string? turnstileToken, IPAddress? address);
    Task<int> GetRemaining();
}
