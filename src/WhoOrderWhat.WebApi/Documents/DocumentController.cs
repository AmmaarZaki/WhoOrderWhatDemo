using System.ComponentModel.DataAnnotations;
using WhoOrderWhat.Shared.Documents.Interfaces.Services;
using WhoOrderWhat.Shared.Documents.Mappers;
using WhoOrderWhat.Shared.Documents.Representations;
using WhoOrderWhat.Shared.Documents.Requests;
using Microsoft.AspNetCore.Mvc;

namespace WhoOrderWhat.WebApi.Documents;

[ApiController]
[Route("api/documents")]
public class DocumentController : ControllerBase
{
    private readonly IDocumentService _documentService;

    public DocumentController(IDocumentService documentService)
    {
        _documentService = documentService;
    }

    [HttpPost("orders/{orderId:guid}/invoice")]
    [Produces(GeneratedPdf.PdfContentType)]
    public async Task<IActionResult> GenerateInvoice(
        [FromRoute] Guid orderId, [FromBody, MaxLength(20)] List<ExtraCostRequest> requests)
    {
        var pdf = await _documentService.GenerateInvoice(orderId, requests.Select(x => x.ToModel()).ToList());

        return File(pdf.Content, pdf.ContentType, pdf.FileName);
    }
}
