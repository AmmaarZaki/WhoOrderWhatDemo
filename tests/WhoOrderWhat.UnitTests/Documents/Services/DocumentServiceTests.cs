using System.Text;
using WhoOrderWhat.Service.Documents;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Documents.Representations;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.Shared.Solutions.Enums;
using WhoOrderWhat.Shared.Solutions.Models;
using WhoOrderWhat.UnitTests.Common;
using Moq;
using PdfSharp.Pdf.IO;
using UglyToad.PdfPig;

namespace WhoOrderWhat.UnitTests.Documents.Services;

public class DocumentServiceTests
{
    private readonly Mock<IOrderRepository> _orderRepositoryMock;
    private readonly TestVisitorClock _clock = new();
    private readonly DocumentService _service;

    public DocumentServiceTests()
    {
        _orderRepositoryMock = new Mock<IOrderRepository>();
        _service = new DocumentService(_orderRepositoryMock.Object, _clock);
    }

    private static ProductOrderModel GetProduct(string name = "prod", decimal priceAtOrderCreation = 10m, int quantity = 2) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Price = priceAtOrderCreation,
            Status = ProductStatus.Active,
            Quantity = quantity,
            PriceAtOrderCreation = priceAtOrderCreation,
            DeliveryDate = new DateTime(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc)
        };

    private static SolutionOrderModel GetSolution(string name = "sol", decimal priceAtOrderCreation = 25m) =>
        new()
        {
            Id = Guid.NewGuid(),
            Name = name,
            Price = priceAtOrderCreation,
            Status = SolutionStatus.Active,
            PriceAtOrderCreation = priceAtOrderCreation,
            DeliveryDate = new DateTime(2026, 3, 4, 0, 0, 0, DateTimeKind.Utc)
        };

    private static OrderModel GetOrderModel(
        int number = 7,
        List<ProductOrderModel>? products = null,
        List<SolutionOrderModel>? solutions = null) =>
        new()
        {
            Id = Guid.NewGuid(),
            Number = number,
            Customer = new CustomerModel
            {
                Id = Guid.NewGuid(),
                Name = "Acme Ltd",
                Email = "billing@acme.test",
                Phone = "+44 20 7946 0000",
                Address = "1 Example Street, London"
            },
            Products = products ?? [GetProduct()],
            Solutions = solutions ?? [GetSolution()],
            TotalPrice = 45m,
            OrderDate = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
            Note = "Deliver to the loading bay.",
            Status = OrderStatus.Pending
        };

    private void Arrange(OrderModel order)
    {
        _orderRepositoryMock.Setup(x => x.GetOrder(order.Id)).ReturnsAsync(order);
    }

    private Task<GeneratedPdf> Generate(Guid orderId, List<ExtraCostModel>? extraCosts = null) =>
        _service.GenerateInvoice(orderId, extraCosts ?? []);

    private static int PageCountOf(byte[] pdf)
    {
        using var stream = new MemoryStream(pdf);
        using var document = PdfReader.Open(stream, PdfDocumentOpenMode.Import);
        return document.PageCount;
    }

    private static string TextOf(byte[] pdf)
    {
        using var document = PdfDocument.Open(pdf);
        return string.Join("\n", document.GetPages().Select(p => p.Text));
    }

    [Fact]
    public async Task GenerateInvoice_ReturnsPdfNamedForTheOrder()
    {
        //Arrange
        var order = GetOrderModel();
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        _orderRepositoryMock.Verify(x => x.GetOrder(order.Id), Times.Once());

        Assert.Equal("invoice-7.pdf", result.FileName);
        Assert.Equal("application/pdf", result.ContentType);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(result.Content, 0, 4));
        Assert.Equal(1, PageCountOf(result.Content));
    }

    [Fact]
    public async Task GenerateInvoice_AddsExtraCostsAboveTheTotal()
    {
        //Arrange
        // GetOrderModel has a fixed TotalPrice of 45; extras of 12.50 + 2.50 make the total 60.
        var order = GetOrderModel();
        Arrange(order);
        var extras = new List<ExtraCostModel>
        {
            new() { Name = "Shipping", Price = 12.50m },
            new() { Name = "Tax", Price = 2.50m }
        };

        //Act
        var result = await Generate(order.Id, extras);

        //Assert
        var text = TextOf(result.Content);
        Assert.Contains("Subtotal", text);
        Assert.Contains("£45.00", text);   // subtotal (line-item total)
        Assert.Contains("Shipping", text);
        Assert.Contains("£12.50", text);
        Assert.Contains("Tax", text);
        Assert.Contains("£2.50", text);
        Assert.Contains("£60.00", text);   // grand total = 45 + 12.50 + 2.50
    }

    [Fact]
    public async Task GenerateInvoice_WithoutExtraCosts_ShowsNoSubtotalLine()
    {
        //Arrange
        var order = GetOrderModel();
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        var text = TextOf(result.Content);
        Assert.DoesNotContain("Subtotal", text);   // a plain order keeps the single total line
        Assert.Contains("Amount Due", text);
        Assert.Contains("£45.00", text);            // total equals the line-item total
    }

    [Fact]
    public async Task GenerateInvoice_NoService_UsesDateOnlyDeliveryColumn()
    {
        //Arrange
        var product = GetProduct("Widget", 100m, 2);
        product.DeliveryDate = new DateTime(2026, 3, 4, 14, 30, 0, DateTimeKind.Utc);
        var order = GetOrderModel(products: [product], solutions: []);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        var text = TextOf(result.Content);
        Assert.Contains("Delivery Date", text);
        Assert.DoesNotContain("Delivery Date & Time", text);   // header stays date-only without a service
        Assert.Contains("04 Mar 2026", text);
        Assert.DoesNotContain("2:30 PM", text);                // products never show a time
    }

    [Fact]
    public async Task GenerateInvoice_RendersReferenceTableBillFromAndNoStatus()
    {
        //Arrange
        var order = GetOrderModel(number: 16, products: [GetProduct("Widget", 100m, 2)], solutions: []);
        Arrange(order);
        _clock.Today = new DateTime(2026, 12, 24);

        //Act
        var result = await Generate(order.Id);

        //Assert
        var text = TextOf(result.Content);
        Assert.Contains("Invoice#", text);                     // reference table label
        Assert.Contains("Date Issued", text);
        Assert.Contains("24 Dec 2026", text);                  // issued on the visitor's today
        Assert.Contains("BILL TO", text);
        Assert.Contains("BILL FROM", text);
        Assert.Contains("Demo Bakery", text);                    // seller username in BILL FROM
        Assert.Contains("12 Example Lane, London", text);
        Assert.Contains("Quantity", text);                     // item header renamed from "Qty"
        Assert.DoesNotContain("Status", text);                 // status removed
    }

    [Fact]
    public async Task GenerateInvoice_IncludesDeliveryDateAndTime()
    {
        //Arrange
        var product = GetProduct("Widget", 100m, 2);
        product.DeliveryDate = new DateTime(2026, 3, 4, 14, 30, 0, DateTimeKind.Utc);
        var solution = new SolutionOrderModel
        {
            Id = Guid.NewGuid(),
            Name = "On-site installation",
            Price = 450m,
            Status = SolutionStatus.Active,
            PriceAtOrderCreation = 450m,
            DeliveryDate = new DateTime(2026, 7, 9, 9, 0, 0, DateTimeKind.Utc)
        };
        var order = GetOrderModel(products: [product], solutions: [solution]);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        var text = TextOf(result.Content);
        Assert.Contains("Delivery Date & Time", text);         // invoice now carries the delivery column
        Assert.Contains("9:00 AM - 09 Jul 2026", text);        // service shows time then date
        Assert.Contains("04 Mar 2026", text);                  // product date
        Assert.DoesNotContain("2:30 PM", text);                // products never show a time
    }

    [Fact]
    public async Task GenerateInvoice_RendersOrderWithNoLineItems()
    {
        //Arrange
        var order = GetOrderModel(products: [], solutions: []);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        Assert.Equal("%PDF", Encoding.ASCII.GetString(result.Content, 0, 4));
        Assert.Equal(1, PageCountOf(result.Content));
    }

    [Fact]
    public async Task GenerateInvoice_SpillsOntoMorePages_WhenLineItemsOverflow()
    {
        //Arrange
        var products = Enumerable.Range(0, 60).Select(i => GetProduct($"product {i}")).ToList();
        var order = GetOrderModel(products: products, solutions: []);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        Assert.True(PageCountOf(result.Content) > 1);
    }

    [Fact]
    public async Task GenerateInvoice_WrapsLongDescriptions()
    {
        //Arrange
        var longName = string.Join(' ', Enumerable.Repeat("extremely-detailed-product-description", 12));
        var order = GetOrderModel(products: [GetProduct(longName)], solutions: []);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        Assert.Equal("%PDF", Encoding.ASCII.GetString(result.Content, 0, 4));
    }

    [Fact]
    public async Task GenerateInvoice_PropagatesNotFound_WhenOrderIsMissing()
    {
        //Arrange
        var orderId = Guid.NewGuid();
        _orderRepositoryMock
            .Setup(x => x.GetOrder(orderId))
            .ThrowsAsync(new NotFoundException($"Order '{orderId}' was not found."));

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(
            () => Generate(orderId));
    }


    [Fact]
    public async Task GenerateInvoice_PrintsServiceTimesOnTheVisitorsClock()
    {
        //Arrange — 9 am in Kuala Lumpur is stored as 1 am UTC
        _clock.TimeZone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Kuala_Lumpur");
        var solution = GetSolution();
        solution.DeliveryDate = new DateTime(2026, 7, 9, 1, 0, 0, DateTimeKind.Utc);
        var order = GetOrderModel(products: [], solutions: [solution]);
        Arrange(order);

        //Act
        var result = await Generate(order.Id);

        //Assert
        Assert.Contains("9:00 AM - 09 Jul 2026", TextOf(result.Content));
    }
}
