using System.ComponentModel.DataAnnotations;
namespace WhoOrderWhat.Shared.Documents.Requests;

public class ExtraCostRequest
{
    [StringLength(100, MinimumLength = 1)]
    public required string Name { get; set; }
    [Range(0, 1_000_000)]
    public decimal Price { get; set; }
}
