using System.ComponentModel.DataAnnotations;
namespace WhoOrderWhat.Shared.Orders.Request;

public class ExtractOrderRequest
{
    [StringLength(1000, MinimumLength = 1)]
    public required string ConversationText { get; set; }
}
