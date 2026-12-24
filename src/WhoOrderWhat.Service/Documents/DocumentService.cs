using WhoOrderWhat.Shared.Business;
using WhoOrderWhat.Shared.Documents.Interfaces.Services;
using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Documents.Representations;
using WhoOrderWhat.Shared.Orders.Interfaces.Repositories;
using WhoOrderWhat.Shared.Orders.Mappers;
using WhoOrderWhat.Shared.Time;

namespace WhoOrderWhat.Service.Documents;

public class DocumentService : IDocumentService
{
    private readonly IOrderRepository _orderRepository;
    private readonly IVisitorClock _clock;

    public DocumentService(IOrderRepository orderRepository, IVisitorClock clock)
    {
        _orderRepository = orderRepository;
        _clock = clock;
    }

    public async Task<GeneratedPdf> GenerateInvoice(Guid orderId, List<ExtraCostModel> extraCosts)
    {
        var order = (await _orderRepository.GetOrder(orderId)).ToRepresentation();

        // Stored in UTC; printed as the times the visitor picked.
        foreach (var product in order.Products)
            product.DeliveryDate = _clock.ToLocal(product.DeliveryDate);
        foreach (var solution in order.Solutions)
            solution.DeliveryDate = _clock.ToLocal(solution.DeliveryDate);

        return new GeneratedPdf
        {
            Content = InvoiceRenderer.Render(order, DemoBusiness.Bakery, extraCosts, _clock.Today),
            FileName = $"invoice-{order.Number}.pdf"
        };
    }
}
