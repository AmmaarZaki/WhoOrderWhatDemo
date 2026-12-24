using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Extraction.Interfaces;
using WhoOrderWhat.Shared.Ollama.Qwen3.Mappers;
using WhoOrderWhat.Shared.Ollama.Qwen3.Representations;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Interfaces.Services;
using WhoOrderWhat.Shared.Orders.Mappers;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Orders.Representations;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Time;
using WhoOrderWhat.Shared.Exceptions;

namespace WhoOrderWhat.Service.Orders;

public class OrderService : IOrderService
{
    private readonly IExtractionClient _extractionClient;
    private readonly IOrderRepository _orderRepository;
    
    private readonly ICustomerService _customerService;
    private readonly IProductService _productService;
    private readonly ISolutionService _solutionService;
    private readonly IVisitorClock _clock;

    public OrderService(
        IExtractionClient extractionClient,
        IOrderRepository orderRepository,
        ICustomerService customerService,
        IProductService productService,
        ISolutionService solutionService,
        IVisitorClock clock)
    {
        _extractionClient = extractionClient;
        _orderRepository = orderRepository;
        _customerService = customerService;
        _productService = productService;
        _solutionService = solutionService;
        _clock = clock;
    }

    public async Task<ExtractedOrder> ExtractOrder(ExtractOrderModel model)
    {
        var customers = await _customerService.GetCustomers();
        var products = await _productService.GetProducts();
        var solutions = await _solutionService.GetSolutions();

        model.KnownCustomers = customers.Select(x => x.Name).ToList();
        model.KnownProducts = products.Select(x => x.Name).ToList();
        model.KnownSolutions = solutions.Select(x => x.Name).ToList();

        var extractedOrder = await _extractionClient.ExtractOrder(model);
        return extractedOrder.ToRepresentation(_clock.Today);
    }

    public async Task CreateOrder(OrderModel model)
    {
        if (!await _customerService.CustomerExists(model.Customer.Id))
        {
            model.Customer.Id = await _customerService.CreateCustomer(model.Customer);
        }

        // The same new item can be on two lines (soap for Friday, soap for Saturday): add it once.
        var newProducts = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var product in model.Products)
        {
            if (await _productService.ProductExists(product.Id))
                continue;
            if (!newProducts.TryGetValue(product.Name, out var id))
                newProducts[product.Name] = id = await _productService.CreateProduct(product);
            product.Id = id;
        }

        var newSolutions = new Dictionary<string, Guid>(StringComparer.OrdinalIgnoreCase);
        foreach (var solution in model.Solutions)
        {
            if (await _solutionService.SolutionExists(solution.Id))
                continue;
            if (!newSolutions.TryGetValue(solution.Name, out var id))
                newSolutions[solution.Name] = id = await _solutionService.CreateSolution(solution);
            solution.Id = id;
        }

        model.TotalPrice = TotalOf(model);
        model.OrderDate = DateTime.UtcNow;

        await _orderRepository.CreateOrder(model);
    }

    public async Task<List<Order>> GetOrders()
    {
        var orders = await _orderRepository.GetOrders();
        return orders.Select(x => x.ToRepresentation()).ToList();
    }

    public async Task UpdateOrder(Guid id, OrderModel model)
    {
        await EnsureEverythingExists(model);

        // Always worked out here: a total sent by the browser cannot be trusted.
        model.TotalPrice = TotalOf(model);

        await _orderRepository.UpdateOrder(id, model);
    }

    public async Task UpdateOrderStatus(Guid id, OrderStatus status)
    {
        await _orderRepository.UpdateOrderStatus(id, status);
    }

    private static decimal TotalOf(OrderModel model) =>
        model.Products.Sum(x => x.PriceAtOrderCreation * x.Quantity) + model.Solutions.Sum(x => x.PriceAtOrderCreation);

    // These lookups only see the visitor's own workspace, so an order can never point outside it.
    private async Task EnsureEverythingExists(OrderModel model)
    {
        if (!await _customerService.CustomerExists(model.Customer.Id))
            throw new BadRequestException("That customer does not exist.");

        foreach (var id in model.Products.Select(x => x.Id).Distinct())
            if (!await _productService.ProductExists(id))
                throw new BadRequestException("One of the products does not exist.");

        foreach (var id in model.Solutions.Select(x => x.Id).Distinct())
            if (!await _solutionService.SolutionExists(id))
                throw new BadRequestException("One of the services does not exist.");
    }
}
