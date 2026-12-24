using WhoOrderWhat.DataAccess.Customers.Entities;
using WhoOrderWhat.Shared.Customers.Models;

namespace WhoOrderWhat.DataAccess.Customers.Mappers;

public static class CustomerEntityMapper
{
    public static CustomerEntity ToEntity(this CustomerModel model)
    {
        return new CustomerEntity
        {
            Name = model.Name,
            Email = model.Email,
            Phone = model.Phone,
            Address = model.Address
        };
    }
    
    public static CustomerModel ToModel(this CustomerEntity entity)
    {
        return new CustomerModel
        {
            Id = entity.Id,
            Name = entity.Name,
            Email = entity.Email,
            Phone = entity.Phone,
            Address = entity.Address
        };
    }
}
