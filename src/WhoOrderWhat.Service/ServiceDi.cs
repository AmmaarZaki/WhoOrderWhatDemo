using WhoOrderWhat.Service.Customers;
using WhoOrderWhat.Service.Documents;
using WhoOrderWhat.Service.Orders;
using WhoOrderWhat.Service.Products;
using WhoOrderWhat.Service.Solutions;
using WhoOrderWhat.Service.Usage;
using WhoOrderWhat.Service.Workspaces;
using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Documents.Interfaces.Services;
using WhoOrderWhat.Shared.Orders.Interfaces.Services;
using WhoOrderWhat.Shared.Products.Interfaces.Services;
using WhoOrderWhat.Shared.Solutions.Interfaces.Services;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Services;
using Microsoft.Extensions.DependencyInjection;

namespace WhoOrderWhat.Service;

public static class ServiceDi
{
    public static IServiceCollection AddServices(this IServiceCollection services)
    {
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<ISolutionService, SolutionService>();
        services.AddScoped<IDocumentService, DocumentService>();
        services.AddScoped<IWorkspaceService, WorkspaceService>();
        services.AddScoped<IExtractionGateService, ExtractionGateService>();

        return services;
    }
}
