using WhoOrderWhat.Repository.Customers;
using WhoOrderWhat.Repository.Orders;
using WhoOrderWhat.Repository.Products;
using WhoOrderWhat.Repository.Solutions;
using WhoOrderWhat.Repository.Usage;
using WhoOrderWhat.Repository.Workspaces;
using WhoOrderWhat.Shared.Customers.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Products.Interfaces.Repositories;
using WhoOrderWhat.Shared.Solutions.Interfaces.Repositories;
using WhoOrderWhat.Shared.Usage.Interfaces;
using WhoOrderWhat.Shared.Workspaces.Interfaces.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace WhoOrderWhat.Repository;

public static class RepositoryDi
{
    public static IServiceCollection AddRepository(this IServiceCollection repositories)
    {
        repositories.AddScoped<IOrderRepository, OrderRepository>();
        repositories.AddScoped<ICustomerRepository, CustomerRepository>();
        repositories.AddScoped<IProductRepository, ProductRepository>();
        repositories.AddScoped<ISolutionRepository, SolutionRepository>();
        repositories.AddScoped<IWorkspaceRepository, WorkspaceRepository>();
        repositories.AddScoped<IExtractionUsageRepository, ExtractionUsageRepository>();

        return repositories;
    }
}
