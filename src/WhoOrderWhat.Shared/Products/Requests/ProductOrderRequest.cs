using System.ComponentModel.DataAnnotations;
namespace WhoOrderWhat.Shared.Products.Requests;

public class ProductOrderRequest : ProductRequest
{
    [Range(1, 10_000)]
    public int Quantity { get; set; }
    public DateTime DeliveryDate { get; set; }
}
