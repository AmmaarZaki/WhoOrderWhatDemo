using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.Repository.Customers;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.UnitTests.Common;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.UnitTests.Customers.Repositories;

public class CustomerRepositoryTests
{
    private static readonly TestCurrentWorkspace CurrentWorkspace = new(Guid.NewGuid());

    private static DbContextOptions<AppDbContext> NewOptions() =>
        new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    [Fact]
    public async Task CreateCustomer_PersistsAndReturnsGeneratedId()
    {
        //Arrange
        var options = NewOptions();
        Guid returnedId;

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            returnedId = await new CustomerRepository(context)
                .CreateCustomer(new CustomerModel { Name = "cust", Email = "e@e.com" });
        }

        //Assert
        Assert.NotEqual(Guid.Empty, returnedId);
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var customer = await context.Customers.SingleAsync();
            Assert.Equal(returnedId, customer.Id);
            Assert.Equal("cust", customer.Name);
        }
    }

    [Fact]
    public async Task CustomerExists_ReturnsTrue_WhenCustomerExists()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Customers.Add(new CustomerEntity { Id = id, Name = "cust" });
            await seed.SaveChangesAsync();
        }

        //Act & Assert
        await using var context = new AppDbContext(options, CurrentWorkspace);
        Assert.True(await new CustomerRepository(context).CustomerExists(id));
    }

    [Fact]
    public async Task CustomerExists_ReturnsFalse_WhenCustomerMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);

        //Act & Assert
        Assert.False(await new CustomerRepository(context).CustomerExists(Guid.NewGuid()));
    }

    [Fact]
    public async Task GetCustomers_ReturnsAllCustomers()
    {
        //Arrange
        var options = NewOptions();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Customers.AddRange(
                new CustomerEntity { Id = Guid.NewGuid(), Name = "a" },
                new CustomerEntity { Id = Guid.NewGuid(), Name = "b" });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new CustomerRepository(context).GetCustomers();

        //Assert
        Assert.Equal(2, result.Count);
    }

    [Fact]
    public async Task GetCustomer_ReturnsCustomer()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Customers.Add(new CustomerEntity { Id = id, Name = "cust", Email = "e@e.com" });
            await seed.SaveChangesAsync();
        }

        //Act
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var result = await new CustomerRepository(context).GetCustomer(id);

        //Assert
        Assert.Equal(id, result.Id);
        Assert.Equal("cust", result.Name);
    }

    [Fact]
    public async Task GetCustomer_Throws_WhenCustomerMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new CustomerRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() => repository.GetCustomer(Guid.NewGuid()));
    }

    [Fact]
    public async Task UpdateCustomer_UpdatesFields()
    {
        //Arrange
        var options = NewOptions();
        var id = Guid.NewGuid();
        await using (var seed = new AppDbContext(options, CurrentWorkspace))
        {
            seed.Customers.Add(new CustomerEntity { Id = id, Name = "old", Email = "old@e.com" });
            await seed.SaveChangesAsync();
        }

        //Act
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            await new CustomerRepository(context).UpdateCustomer(id, new CustomerModel
            {
                Id = id,
                Name = "new",
                Email = "new@e.com",
                Phone = "123",
                Address = "street"
            });
        }

        //Assert
        await using (var context = new AppDbContext(options, CurrentWorkspace))
        {
            var customer = await context.Customers.SingleAsync();
            Assert.Equal("new", customer.Name);
            Assert.Equal("new@e.com", customer.Email);
            Assert.Equal("123", customer.Phone);
            Assert.Equal("street", customer.Address);
        }
    }

    [Fact]
    public async Task UpdateCustomer_Throws_WhenCustomerMissing()
    {
        //Arrange
        var options = NewOptions();
        await using var context = new AppDbContext(options, CurrentWorkspace);
        var repository = new CustomerRepository(context);

        //Act & Assert
        await Assert.ThrowsAsync<NotFoundException>(() =>
            repository.UpdateCustomer(Guid.NewGuid(), new CustomerModel { Name = "x" }));
    }
}
