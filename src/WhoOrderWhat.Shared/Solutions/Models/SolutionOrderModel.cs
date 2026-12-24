namespace WhoOrderWhat.Shared.Solutions.Models;

public class SolutionOrderModel : SolutionModel
{
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
