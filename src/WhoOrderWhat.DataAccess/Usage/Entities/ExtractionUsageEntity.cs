namespace WhoOrderWhat.DataAccess.Usage.Entities;

public class ExtractionUsageEntity
{
    public DateOnly Day { get; set; }
    public required string Scope { get; set; }
    public int Count { get; set; }
}
