using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Customers.Representation;

namespace WhoOrderWhat.Shared.Customers.Interfaces.Services;

public interface ICustomerService
{
    Task<List<Customer>> GetCustomers();
    Task<Customer> GetCustomer(Guid id);
    Task<Guid> CreateCustomer(CustomerModel model);
    Task UpdateCustomer(Guid id, CustomerModel model);
    Task<bool> CustomerExists(Guid id);
}
