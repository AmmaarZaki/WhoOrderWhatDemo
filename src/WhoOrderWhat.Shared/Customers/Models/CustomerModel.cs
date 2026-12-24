namespace WhoOrderWhat.Shared.Customers.Models;

public class CustomerModel
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
