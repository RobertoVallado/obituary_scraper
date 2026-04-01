namespace ObituaryScraper.Infrastructure.Progress;

/// <summary>
/// Tracks the progress of a scraping run for checkpointing purposes.
/// </summary>
public class ScrapeProgress
{
    public string SourceName { get; set; } = string.Empty;
    public int LastPage { get; set; }
    public DateTime LastProcessedDate { get; set; }
}
