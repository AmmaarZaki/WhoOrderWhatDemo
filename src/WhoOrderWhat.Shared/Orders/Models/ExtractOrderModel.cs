namespace WhoOrderWhat.Shared.Orders.Models;

public class ExtractOrderModel
{
    public required string ConversationText { get; set; }
    public List<string> KnownCustomers { get; set; } = [];
    public List<string> KnownProducts { get; set; } = [];
    public List<string> KnownSolutions { get; set; } = [];
}
