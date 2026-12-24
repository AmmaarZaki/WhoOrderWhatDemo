using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Orders.Mappers;
using WhoOrderWhat.DataAccess.Products.Mappers;
using WhoOrderWhat.DataAccess.Solutions.Mappers;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Models;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.Repository.Orders;

public class OrderRepository : IOrderRepository
{
    private readonly AppDbContext _appDbContext;

    public OrderRepository(AppDbContext appDbContext)
    {
        _appDbContext = appDbContext;
    }
    public async Task CreateOrder(OrderModel model)
    {
        var orderEntity = model.ToEntity();
        await _appDbContext.Orders.AddAsync(orderEntity);
        await _appDbContext.SaveChangesAsync();
    }

    public async Task<OrderModel> GetOrder(Guid id)
    {
        var entity = await _appDbContext.Orders
            .Include(x => x.Customer)
            .Include(x => x.Products)
                .ThenInclude(x => x.Product)
            .Include(x => x.Solutions)
                .ThenInclude(x => x.Solution)
            .FirstOrDefaultAsync(x => x.Id == id);

        return entity is null 
            ? throw new NotFoundException($"Order '{id}' was not found.") 
            : entity.ToModel();
    }

    public async Task<List<OrderModel>> GetOrders()
    {
        var orderEntities = await _appDbContext.Orders
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Products)
                .ThenInclude(x => x.Product)
            .Include(x => x.Solutions)
                .ThenInclude(x => x.Solution)
            .ToListAsync();
        
        return orderEntities.Select(x => x.ToModel()).ToList();
    }

    public async Task UpdateOrder(Guid id, OrderModel model)
    {
        var orderEntity = await _appDbContext.Orders
            .Include(x => x.Products)
            .Include(x => x.Solutions)
            .FirstOrDefaultAsync(x => x.Id == id);

        if (orderEntity is null)
        {
            throw new NotFoundException($"Order '{id}' was not found.");
        }

        orderEntity.CustomerId = model.Customer.Id;
        orderEntity.TotalPrice = model.TotalPrice;
        orderEntity.Note = model.Note;

        // Lines are replaced, not matched up: the same product can appear twice on different dates,
        // so a product id does not identify a line.
        orderEntity.Products.Clear();
        orderEntity.Products.AddRange(model.Products.Select(x => x.ToEntity()));
        orderEntity.Solutions.Clear();
        orderEntity.Solutions.AddRange(model.Solutions.Select(x => x.ToEntity()));

        await _appDbContext.SaveChangesAsync();
    }

    public async Task UpdateOrderStatus(Guid id, OrderStatus status)
    {
        var orderEntity = await _appDbContext.Orders
            .FirstOrDefaultAsync(x => x.Id == id);

        if (orderEntity is null)
        {
            throw new NotFoundException($"Order '{id}' was not found.");
        }
        
        orderEntity.Status = status;
        await _appDbContext.SaveChangesAsync();
    }
}
