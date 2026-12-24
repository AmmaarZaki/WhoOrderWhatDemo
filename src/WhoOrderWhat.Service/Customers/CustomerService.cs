using WhoOrderWhat.Shared.Customers.Interfaces.Repositories;
using WhoOrderWhat.Shared.Customers.Interfaces.Services;
using WhoOrderWhat.Shared.Customers.Mappers;
using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Customers.Representation;

namespace WhoOrderWhat.Service.Customers;

public class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;

    public CustomerService(ICustomerRepository customerRepository)
    {
        _customerRepository = customerRepository;
    }

    public async Task<List<Customer>> GetCustomers()
    {
        var customers = await _customerRepository.GetCustomers();
        return customers.Select(x => x.ToRepresentation()).ToList();
    }

    public async Task<Customer> GetCustomer(Guid id)
    {
        return (await _customerRepository.GetCustomer(id)).ToRepresentation();
    }

    public async Task<Guid> CreateCustomer(CustomerModel model)
    {
        return await _customerRepository.CreateCustomer(model);
    }

    public async Task UpdateCustomer(Guid id, CustomerModel model)
    {
        await _customerRepository.UpdateCustomer(id, model);
    }

    public async Task<bool> CustomerExists(Guid id)
    {
        return await _customerRepository.CustomerExists(id);
    }
}
