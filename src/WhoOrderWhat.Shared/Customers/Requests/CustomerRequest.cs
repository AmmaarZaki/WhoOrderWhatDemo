using System.ComponentModel.DataAnnotations;
namespace WhoOrderWhat.Shared.Customers.Requests;

public class CustomerRequest
{
    public Guid Id { get; set; }
    [StringLength(200, MinimumLength = 1)]
    public required string Name { get; set; }
    [StringLength(200)]
    public string? Email { get; set; }
    [StringLength(20)]
    public string? Phone { get; set; }
    [StringLength(500)]
    public string? Address { get; set; }
}
