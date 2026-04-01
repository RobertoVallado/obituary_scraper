namespace ObituaryScraper.Infrastructure.Configuration;

public class ScrapingDefaults
{
    public int DelayMs { get; set; } = 1000;
    public StopConditionsConfig StopConditions { get; set; } = new();
}
