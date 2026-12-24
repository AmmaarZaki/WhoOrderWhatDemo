using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.DataAccess.Orders.Entities;
using WhoOrderWhat.DataAccess.Products.Entities;
using WhoOrderWhat.Repository.Orders;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Orders.Enums;
using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Products.Enums;
using WhoOrderWhat.Shared.Products.Models;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.UnitTests.Orders.Repositories;

public class OrderRepositoryTests
{
    private static readonly TestCurrentWorkspace CurrentWorkspace = new(Guid.NewGuid());

    private static DbContextOptions<AppDbContext> NewOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    [Fact]
    public async Task CreateOrder_PersistsOrderWithProducts()
    {
        //Arrange
        var options = NewOptions();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var model = new OrderModel
        {
            Customer = new CustomerModel { Id = customerId, Name = "cust" },
            Products = new List<ProductOrderModel>
            {
                new()
                {
                    Id = productId,
                    Name = "prod",
                    Price = 10m,
                    Status = ProductStatus.Active,
                    Quantity = 2,
                    PriceAtOrderCreation = 10m,
                    DeliveryDate = DateTime.UtcNow
                }
            },
            Solutions = [],
            TotalPrice = 20m,
            OrderDate = DateTime.UtcNow,
            Note = "note"
        };

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new OrderRepository(context).CreateOrder(model);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var order = await context.Orders.Include(o => o.Products).SingleAsync();
            Assert.Equal(customerId, order.CustomerId);
            Assert.Equal(20m, order.TotalPrice);
            Assert.Equal("note", order.Note);

            var line = Assert.Single(order.Products);
            Assert.Equal(productId, line.ProductId);
            Assert.Equal(2, line.Quantity);
        }
    }

    [Fact]
    public async Task GetOrder_ReturnsMappedOrderWithCustomerAndProducts()
    {
        //Arrange
        var options = NewOptions();
        var customerId = Guid.NewGuid();
        var productId = Guid.NewGuid();
        var orderId = Guid.NewGuid();
        await SeedOrder(options, orderId, customerId, productId);

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new OrderRepository(context).GetOrder(orderId);

        //Assert
        Assert.Equal(orderId, result.Id);
        Assert.Equal(customerId, result.Customer.Id);

        var line = Assert.Single(result.Products);
        Assert.Equal(productId, line.Id);
        Assert.Equal("prod", line.Name);
        Assert.Equal(2, line.Quantity);
    }

    [Fact]
    public async Task GetOrder_Throws_WhenOrderMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new OrderRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.GetOrder(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetOrders_ReturnsAllOrders()
    {
        //Arrange
        var options = NewOptions();
        await SeedOrder(options, Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new OrderRepository(context).GetOrders();

        //Assert
        Assert.Single(result);
    }

    [Fact]
    public async Task UpdateOrder_SyncsProductsAndScalarFields()
    {
        //Arrange
        var options = NewOptions();
        var customerId = Guid.NewGuid();
        var keptProductId = Guid.NewGuid();
        var removedProductId = Guid.NewGuid();
        var addedProductId = Guid.NewGuid();
        var orderId = Guid.NewGuid();

        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Orders.Add(new OrderEntity
            {
                Id = orderId,
                CustomerId = customerId,
                OrderDate = DateTime.UtcNow,
                TotalPrice = 30m,
                Note = "original",
                Status = OrderStatus.Pending,
                Products = new List<ProductOrderEntity>
                {
                    new() { Id = Guid.NewGuid(), ProductId = keptProductId, Quantity = 1, PriceAtOrderCreation = 10m, DeliveryDate = DateTime.UtcNow },
                    new() { Id = Guid.NewGuid(), ProductId = removedProductId, Quantity = 2, PriceAtOrderCreation = 20m, DeliveryDate = DateTime.UtcNow }
                }
            });
            await seed.SaveChangesAsync();
        }

        var model = new OrderModel
        {
            Customer = new CustomerModel { Id = customerId, Name = "cust" },
            Note = "updated",
            Status = OrderStatus.Completed,
            TotalPrice = 999m,
            Products = new List<ProductOrderModel>
            {
                new() { Id = keptProductId, Name = "kept", Quantity = 5, PriceAtOrderCreation = 15m, DeliveryDate = DateTime.UtcNow },
                new() { Id = addedProductId, Name = "added", Quantity = 3, PriceAtOrderCreation = 30m, DeliveryDate = DateTime.UtcNow }
            },
            Solutions = []
        };

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new OrderRepository(context).UpdateOrder(orderId, model);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var order = await context.Orders.Include(o => o.Products).SingleAsync(o => o.Id == orderId);

            Assert.Equal("updated", order.Note);
            // Status is only changed via UpdateOrderStatus, so UpdateOrder leaves it as seeded.
            Assert.Equal(OrderStatus.Pending, order.Status);
            Assert.Equal(999m, order.TotalPrice);

            Assert.Equal(2, order.Products.Count);
            Assert.DoesNotContain(order.Products, p => p.ProductId == removedProductId);

            var kept = order.Products.Single(p => p.ProductId == keptProductId);
            Assert.Equal(5, kept.Quantity);
            Assert.Equal(15m, kept.PriceAtOrderCreation);

            var added = order.Products.Single(p => p.ProductId == addedProductId);
            Assert.Equal(3, added.Quantity);
        }
    }

    [Fact]
    public async Task UpdateOrder_KeepsTheSameProductOnDifferentDatesApart()
    {
        //Arrange
        var options = NewOptions();
        var productId = Guid.NewGuid();
        var friday = new DateTime(2026, 7, 10, 12, 0, 0, DateTimeKind.Utc);
        var saturday = friday.AddDays(1);
        ProductOrderModel Cakes(int quantity, DateTime delivery) =>
            new() { Id = productId, Name = "cake", Quantity = quantity, PriceAtOrderCreation = 10m, DeliveryDate = delivery };

        var model = NewOrderModel();
        model.Products = [Cakes(2, friday), Cakes(3, saturday)];
        Guid orderId;
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new OrderRepository(context).CreateOrder(model);
            orderId = (await context.Orders.SingleAsync()).Id;
        }

        //Act
        model.Products = [Cakes(4, friday), Cakes(5, saturday)];
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new OrderRepository(context).UpdateOrder(orderId, model);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var lines = await context.ProductOrders.OrderBy(x => x.DeliveryDate).ToListAsync();
            Assert.Equal([(4, friday), (5, saturday)], lines.Select(x => (x.Quantity, x.DeliveryDate)));
        }
    }

    [Fact]
    public async Task UpdateOrder_Throws_WhenOrderMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new OrderRepository(context);
        var model = new OrderModel
        {
            Customer = new CustomerModel { Name = "cust" },
            Products = new List<ProductOrderModel>(),
            Solutions = []
        };

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.UpdateOrder(Guid.NewGuid(), model));
    }

    [Fact]
    public async Task UpdateOrderStatus_UpdatesStatus()
    {
        //Arrange
        var options = NewOptions();
        var orderId = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Orders.Add(new OrderEntity
            {
                Id = orderId,
                CustomerId = Guid.NewGuid(),
                OrderDate = DateTime.UtcNow,
                TotalPrice = 10m,
                Status = OrderStatus.Pending
            });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new OrderRepository(context).UpdateOrderStatus(orderId, OrderStatus.Completed);
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var order = await context.Orders.SingleAsync();
            Assert.Equal(OrderStatus.Completed, order.Status);
        }
    }

    [Fact]
    public async Task UpdateOrderStatus_Throws_WhenOrderMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new OrderRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateOrderStatus(Guid.NewGuid(), OrderStatus.Completed));
    }

    [Fact]
    public async Task GetOrders_DoesNotReturnOtherWorkspacesOrders()
    {
        //Arrange
        var options = NewOptions();
        var otherWorkspace = new TestCurrentWorkspace(Guid.NewGuid());
        var orderId = Guid.NewGuid();

        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Orders.Add(new OrderEntity
            {
                Id = orderId,
                CustomerId = Guid.NewGuid(),
                OrderDate = DateTime.UtcNow,
                TotalPrice = 10m,
                Status = OrderStatus.Pending
            });
            await seed.SaveChangesAsync();
        }

        //Act — a different user must not see the order
        await using var context = new AppDbContext(options, otherWorkspace);
        var repository = new OrderRepository(context);
        var result = await repository.GetOrders();

        //Assert
        Assert.Empty(result);
        await Assert.ThrowsAsync<NotFoundException>(() => repository.GetOrder(orderId));
    }

    [Fact]
    public async Task CreateOrder_AssignsSequentialNumbersPerWorkspace()
    {
        //Arrange
        var options = NewOptions();
        var otherWorkspace = new TestCurrentWorkspace(Guid.NewGuid());

        //Act — two orders for CurrentWorkspace, one for a different user
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var repository = new OrderRepository(context);
            await repository.CreateOrder(NewOrderModel());
            await repository.CreateOrder(NewOrderModel());
        }

        await using (var context = new AppDbContext(options, otherWorkspace))
        {
            await new OrderRepository(context).CreateOrder(NewOrderModel());
        }

        //Assert — each user numbers independently starting at 1
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var numbers = await context.Orders
                .OrderBy(o => o.Number)
                .Select(o => o.Number)
                .ToListAsync();
            Assert.Equal(new[] { 1, 2 }, numbers);
        }

        await using (var context = new AppDbContext(options, otherWorkspace))
        {
            var order = await context.Orders.SingleAsync();
            Assert.Equal(1, order.Number);
        }
    }

    private static OrderModel NewOrderModel() =>
        new()
        {
            Customer = new CustomerModel { Id = Guid.NewGuid(), Name = "cust" },
            Products = new List<ProductOrderModel>(),
            Solutions = [],
            TotalPrice = 0m,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending
        };

    private static async Task SeedOrder(DbContextOptions<AppDbContext> options, Guid orderId, Guid customerId, Guid productId)
    {
        await using var seed = new AppDbContext(options, CurrentWorkspace);
        seed.Customers.Add(new CustomerEntity { Id = customerId, Name = "cust" });
        seed.Products.Add(new ProductEntity { Id = productId, Name = "prod", Price = 10m, Status = ProductStatus.Active });
        seed.Orders.Add(new OrderEntity
        {
            Id = orderId,
            CustomerId = customerId,
            OrderDate = DateTime.UtcNow,
            TotalPrice = 20m,
            Status = OrderStatus.Pending,
            Products = new List<ProductOrderEntity>
            {
                new() { Id = Guid.NewGuid(), ProductId = productId, Quantity = 2, PriceAtOrderCreation = 10m, DeliveryDate = DateTime.UtcNow }
            }
        });
        await seed.SaveChangesAsync();
    }
}
