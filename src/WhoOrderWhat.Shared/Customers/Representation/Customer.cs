namespace WhoOrderWhat.Shared.Customers.Representation;

public class Customer
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string? Email { get; set; }
    public string? Phone { get; set; }
    public string? Address { get; set; }
}
