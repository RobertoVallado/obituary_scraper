namespace ObituaryScraper.Infrastructure.Configuration;

public class StopConditionsConfig
{
    public DateTime? FromDate { get; set; }
    public bool StopWhenOlderThanFromDate { get; set; }
    public bool StopWhenDuplicateFound { get; set; }
}
