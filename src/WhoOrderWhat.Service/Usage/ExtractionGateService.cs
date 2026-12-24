using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Turnstile;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.Service.Usage;

public class ExtractionGateService : IExtractionGateService
{
    private const string SiteScope = "site";

    private readonly ITurnstileClient _turnstileClient;
    private readonly IExtractionUsageRepository _usageRepository;
    private readonly ICurrentWorkspace _currentWorkspace;
    private readonly UsageSettings _settings;

    public ExtractionGateService(
        ITurnstileClient turnstileClient,
        IExtractionUsageRepository usageRepository,
        ICurrentWorkspace currentWorkspace,
        IOptions<UsageSettings> settings)
    {
        _turnstileClient = turnstileClient;
        _usageRepository = usageRepository;
        _currentWorkspace = currentWorkspace;
        _settings = settings.Value;
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);
    private string WorkspaceScope => $"workspace:{_currentWorkspace.WorkspaceId}";

    public async Task Admit(string? turnstileToken, IPAddress? address)
    {
        if (!await _turnstileClient.Verify(turnstileToken, address?.ToString()))
        {
            throw new BadRequestException("We couldn't confirm you're human. Please refresh the page and try again.");
        }

        // Counted before the AI runs, so failed or abandoned calls cannot be repeated for free.
        var reached = await _usageRepository.TryReserve(Today,
        [
            new UsageLimit(WorkspaceScope, _settings.WorkspacePerDay,
                $"You've used all {_settings.WorkspacePerDay} AI extractions for today. You can still add orders by hand."),
            new UsageLimit(IpScope(address), _settings.IpPerDay,
                "Your network has reached today's AI extraction limit. You can still add orders by hand."),
            new UsageLimit(SiteScope, _settings.SitePerDay,
                "This demo has reached today's AI extraction limit. You can still add orders by hand.")
        ]);

        if (reached is not null)
        {
            throw new TooManyRequestsException(reached.ReachedMessage);
        }
    }

    public async Task<int> GetRemaining()
    {
        var used = await _usageRepository.GetCount(Today, WorkspaceScope);
        return Math.Max(0, _settings.WorkspacePerDay - used);
    }

    private string IpScope(IPAddress? address)
    {
        var hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(_settings.IpHashKey), NetworkOf(address));
        return $"ip:{Convert.ToHexString(hash)}";
    }

    private static byte[] NetworkOf(IPAddress? address)
    {
        if (address is null)
            return [];

        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        var bytes = address.GetAddressBytes();
        // One household gets a whole IPv6 /64, so counting full addresses would be trivial to dodge.
        return address.AddressFamily == AddressFamily.InterNetworkV6 ? bytes[..8] : bytes;
    }
}
