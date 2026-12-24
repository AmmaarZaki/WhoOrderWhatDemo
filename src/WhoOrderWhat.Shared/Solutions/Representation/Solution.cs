using WhoOrderWhat.Shared.Solutions.Enums;

namespace WhoOrderWhat.Shared.Solutions.Representation;

public class Solution
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public decimal Price { get; set; }
    public SolutionStatus Status { get; set; }
}
