using WhoOrderWhat.Shared.Customers.Models;
using WhoOrderWhat.Shared.Customers.Representation;
using WhoOrderWhat.Shared.Customers.Requests;

namespace WhoOrderWhat.Shared.Customers.Mappers;

public static class CustomerMapper
{
    public static Customer ToRepresentation(this CustomerModel model)
    {
        return new Customer
        {
            Id = model.Id,
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone,
            Address = model.Address
        };
    }
    
    public static CustomerModel ToModel(this CustomerRequest request)
    {
        return new CustomerModel
        {
            Id = request.Id,
            Name = request.Name,
            Email = request.Email,
            Phone = request.Phone,
            Address = request.Address
        };
    }
}
