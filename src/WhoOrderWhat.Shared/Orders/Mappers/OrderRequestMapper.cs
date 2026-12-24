using WhoOrderWhat.Shared.Orders.Models;
using WhoOrderWhat.Shared.Orders.Request;

namespace WhoOrderWhat.Shared.Orders.Mappers;

public static class OrderRequestMapper
{
    public static ExtractOrderModel ToModel(this ExtractOrderRequest request)
    {
        return new ExtractOrderModel
        {
            ConversationText = request.ConversationText
        };
    }
}
