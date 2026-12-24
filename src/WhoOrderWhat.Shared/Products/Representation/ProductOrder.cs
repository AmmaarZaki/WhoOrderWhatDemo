namespace WhoOrderWhat.Shared.Products.Representation;

public class ProductOrder : Product
{
    public int Quantity { get; set; }
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
