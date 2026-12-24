using System.ComponentModel.DataAnnotations;
using WhoOrderWhat.Shared.Solutions.Enums;

namespace WhoOrderWhat.Shared.Solutions.Requests;

public class CreateSolutionRequest
{
    [StringLength(300, MinimumLength = 1)]
    public required string Name { get; set; }
    [Range(0, 1_000_000)]
    public decimal Price { get; set; }
    [EnumDataType(typeof(SolutionStatus))]
    public SolutionStatus Status { get; set; }
}
