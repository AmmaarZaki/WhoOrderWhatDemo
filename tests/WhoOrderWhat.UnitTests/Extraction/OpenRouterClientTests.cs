using System.Net;
using System.Text;
using System.Text.Json;
using WhoOrderWhat.Client.OpenRouter;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Extraction;
using WhoOrderWhat.Shared.Orders.Models;
using Microsoft.Extensions.Options;

namespace WhoOrderWhat.UnitTests.Extraction;

public class OpenRouterClientTests
{
    private sealed class StubHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public string? SentBody { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            SentBody = await request.Content!.ReadAsStringAsync(token);
            return new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
        }
    }

    private static OpenRouterClient ClientOn(StubHandler handler) =>
        new(new HttpClient(handler) { BaseAddress = new Uri("https://ai.test/api/v1/") },
            Options.Create(new OpenRouterSettings()));

    private static string ReplyWith(string content) =>
        JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } });

    private static readonly ExtractOrderModel Message = new() { ConversationText = "2 cakes please" };

    [Fact]
    public async Task ExtractOrder_ReadsTheOrderAndCapsTheReply()
    {
        var handler = new StubHandler(HttpStatusCode.OK, ReplyWith(
            """{"customer_name":"Sarah Tan","products":[{"product_name":"Cake","quantity":2,"delivery_date":null}],"solutions":[],"note":null}"""));

        var order = await ClientOn(handler).ExtractOrder(Message);

        Assert.Equal("Sarah Tan", order.CustomerName);
        Assert.Equal(2, Assert.Single(order.Products).Quantity);
        using var sent = JsonDocument.Parse(handler.SentBody!);
        Assert.Equal(1024, sent.RootElement.GetProperty("max_tokens").GetInt32());
    }

    [Fact]
    public async Task ExtractOrder_ReportsTheAiAsUnavailable_WhenCreditRunsOut()
    {
        var handler = new StubHandler(HttpStatusCode.PaymentRequired, "{}");

        await Assert.ThrowsAsync<ServiceUnavailableException>(() => ClientOn(handler).ExtractOrder(Message));
    }

    [Theory]
    [InlineData("")]
    [InlineData("""{"customer_name":"Sar""")]
    public async Task ExtractOrder_AsksForARewording_WhenTheReplyIsUnusable(string content)
    {
        var handler = new StubHandler(HttpStatusCode.OK, ReplyWith(content));

        await Assert.ThrowsAsync<BadRequestException>(() => ClientOn(handler).ExtractOrder(Message));
    }
}
