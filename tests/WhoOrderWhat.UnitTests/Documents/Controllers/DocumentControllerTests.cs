using WhoOrderWhat.Shared.Documents.Interfaces.Services;
using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Documents.Representations;
using WhoOrderWhat.Shared.Documents.Requests;
using WhoOrderWhat.WebApi.Documents;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace WhoOrderWhat.UnitTests.Documents.Controllers;

public class DocumentControllerTests
{
    private readonly Mock<IDocumentService> _documentServiceMock;
    private readonly DocumentController _controller;

    public DocumentControllerTests()
    {
        _documentServiceMock = new Mock<IDocumentService>();
        _controller = new DocumentController(_documentServiceMock.Object);
    }

    private static GeneratedPdf GetGeneratedPdf() =>
        new()
        {
            Content = [1, 2, 3],
            FileName = "invoice-7.pdf"
        };

    [Fact]
    public async Task GenerateInvoice_200_File()
    {
        //Arrange
        var orderId = Guid.NewGuid();
        var pdf = GetGeneratedPdf();
        _documentServiceMock
            .Setup(x => x.GenerateInvoice(orderId, It.IsAny<List<ExtraCostModel>>()))
            .ReturnsAsync(pdf);
        var requests = new List<ExtraCostRequest> { new() { Name = "Shipping", Price = 10m } };

        //Act
        var result = await _controller.GenerateInvoice(orderId, requests);

        //Assert
        _documentServiceMock.Verify(
            x => x.GenerateInvoice(
                orderId,
                It.Is<List<ExtraCostModel>>(m => m.Count == 1 && m[0].Name == "Shipping" && m[0].Price == 10m)),
            Times.Once());
        _documentServiceMock.VerifyNoOtherCalls();

        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.Equal("invoice-7.pdf", fileResult.FileDownloadName);
        Assert.Same(pdf.Content, fileResult.FileContents);
    }

}
