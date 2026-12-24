using WhoOrderWhat.Shared.Customers.Models;

namespace WhoOrderWhat.Shared.Customers.Interfaces.Repositories;

public interface ICustomerRepository
{
    Task<Guid> CreateCustomer(CustomerModel model);
    Task<bool> CustomerExists(Guid id);
    Task<List<CustomerModel>> GetCustomers();
    Task<CustomerModel> GetCustomer(Guid id);
    Task UpdateCustomer(Guid id, CustomerModel model);
}
