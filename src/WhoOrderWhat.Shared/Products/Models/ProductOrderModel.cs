namespace WhoOrderWhat.Shared.Products.Models;

public class ProductOrderModel : ProductModel
{
    public int Quantity { get; set; }
    public decimal PriceAtOrderCreation { get; set; }
    public DateTime DeliveryDate { get; set; }
}
