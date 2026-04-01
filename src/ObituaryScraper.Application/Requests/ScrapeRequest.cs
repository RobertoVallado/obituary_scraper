namespace ObituaryScraper.Application.Requests;

public class ScrapeRequest
{
    public string SourceName { get; set; } = string.Empty;
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
    public bool StopWhenOlderThanFromDate { get; set; }
    public bool StopWhenDuplicateFound { get; set; }
}
