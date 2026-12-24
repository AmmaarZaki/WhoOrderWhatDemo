using System.Net;
using WhoOrderWhat.Service.Usage;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Turnstile;
using WhoOrderWhat.Shared.Usage;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.Extensions.Options;
using Moq;

namespace WhoOrderWhat.UnitTests.Usage;

public class ExtractionGateServiceTests
{
    private readonly Mock<ITurnstileClient> _turnstileMock = new();
    private readonly Mock<IExtractionUsageRepository> _usageMock = new();
    private readonly List<IReadOnlyList<UsageLimit>> _reservations = [];
    private readonly ExtractionGateService _service;

    public ExtractionGateServiceTests()
    {
        _turnstileMock.Setup(x => x.Verify("human", It.IsAny<string?>())).ReturnsAsync(true);
        _usageMock
            .Setup(x => x.TryReserve(It.IsAny<DateOnly>(), Capture.In(_reservations)))
            .ReturnsAsync((UsageLimit?)null);
        _service = new ExtractionGateService(
            _turnstileMock.Object,
            _usageMock.Object,
            new TestCurrentWorkspace(Guid.NewGuid()),
            Options.Create(new UsageSettings { IpHashKey = "key" }));
    }

    private async Task<string> IpScopeFor(string address)
    {
        await _service.Admit("human", IPAddress.Parse(address));
        return Assert.Single(_reservations[^1], x => x.Scope.StartsWith("ip:")).Scope;
    }

    [Fact]
    public async Task Admit_RefusesBotsWithoutSpendingAnything()
    {
        await Assert.ThrowsAsync<BadRequestException>(() => _service.Admit("bot", IPAddress.Loopback));

        _usageMock.VerifyNoOtherCalls();
    }

    [Fact]
    public async Task Admit_ExplainsWhichLimitWasReached()
    {
        _usageMock
            .Setup(x => x.TryReserve(It.IsAny<DateOnly>(), It.IsAny<IReadOnlyList<UsageLimit>>()))
            .ReturnsAsync(new UsageLimit("site", 1, "site is full"));

        var exception = await Assert.ThrowsAsync<TooManyRequestsException>(
            () => _service.Admit("human", IPAddress.Loopback));

        Assert.Equal("site is full", exception.Message);
    }

    [Fact]
    public async Task Admit_CountsAnIpv6NetworkAsOneVisitor()
    {
        var first = await IpScopeFor("2001:db8:1:2::1");

        Assert.Equal(first, await IpScopeFor("2001:db8:1:2:ffff::9"));
        Assert.NotEqual(first, await IpScopeFor("2001:db8:1:3::1"));
    }

    [Fact]
    public async Task Admit_NeverStoresTheRawAddress()
    {
        Assert.DoesNotContain("203.0.113.7", await IpScopeFor("203.0.113.7"));
    }
}
