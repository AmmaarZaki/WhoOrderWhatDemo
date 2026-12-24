using WhoOrderWhat.DataAccess;
using WhoOrderWhat.DataAccess.Customers.Mappers;
using WhoOrderWhat.Shared.Customers.Interfaces.Repositories;
using WhoOrderWhat.Shared.Exceptions;
using WhoOrderWhat.Shared.Customers.Models;
using Microsoft.EntityFrameworkCore;

namespace WhoOrderWhat.Repository.Customers;

public class CustomerRepository : ICustomerRepository
{
    private readonly AppDbContext _appDbContext;

    public CustomerRepository(AppDbContext appDbContext)
    {
        _appDbContext = appDbContext;
    }
    
    public async Task<Guid> CreateCustomer(CustomerModel model)
    {
        var customerEntity = model.ToEntity();
        await _appDbContext.Customers.AddAsync(customerEntity);
        await _appDbContext.SaveChangesAsync();
        return customerEntity.Id;
    }

    public async Task<bool> CustomerExists(Guid id)
    {
        return await _appDbContext.Customers.AnyAsync(x => x.Id == id);
    }

    public async Task<List<CustomerModel>> GetCustomers()
    {
        var customerEntities = await _appDbContext.Customers
            .AsNoTracking()
            .ToListAsync();
        
        return customerEntities.Select(x => x.ToModel()).ToList();
    }

    public async Task<CustomerModel> GetCustomer(Guid id)
    {
        var customerEntity = await _appDbContext.Customers.FirstOrDefaultAsync(x => x.Id == id);

        return customerEntity is null
            ? throw new NotFoundException($"Customer '{id}' was not found.")
            : customerEntity.ToModel();
    }

    public async Task UpdateCustomer(Guid id, CustomerModel model)
    {
        var customerEntity = await _appDbContext.Customers.FirstOrDefaultAsync(x => x.Id == id);

        if (customerEntity is null)
        {
            throw new NotFoundException($"Customer '{id}' was not found.");
        }
        
        customerEntity.Name = model.Name;
        customerEntity.Email = model.Email;
        customerEntity.Phone = model.Phone;
        customerEntity.Address = model.Address;
        await _appDbContext.SaveChangesAsync();
    }
}
