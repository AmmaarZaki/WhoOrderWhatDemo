namespace WhoOrderWhat.Shared.Solutions.Representation;

public class SolutionOrder : Solution
{
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
