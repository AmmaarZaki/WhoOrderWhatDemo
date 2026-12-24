using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Documents.Representations;

namespace WhoOrderWhat.Shared.Documents.Interfaces.Services;

public interface IDocumentService
{
    Task<GeneratedPdf> GenerateInvoice(Guid orderId, List<ExtraCostModel> extraCosts);
}
