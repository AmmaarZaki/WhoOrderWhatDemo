namespace WhoOrderWhat.Shared.Documents.Representations;

public class GeneratedPdf
{
    public const string PdfContentType = "application/pdf";

    public required byte[] Content { get; set; }
    public required string FileName { get; set; }
    public string ContentType => PdfContentType;
}
