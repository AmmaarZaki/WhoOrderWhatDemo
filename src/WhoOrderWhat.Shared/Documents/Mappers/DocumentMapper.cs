using WhoOrderWhat.Shared.Documents.Models;
using WhoOrderWhat.Shared.Documents.Requests;

namespace WhoOrderWhat.Shared.Documents.Mappers;

public static class DocumentMapper
{
    public static ExtraCostModel ToModel(this ExtraCostRequest request)
    {
        return new ExtraCostModel
        {
            Name = request.Name,
            Price = request.Price
        };
    }
}
