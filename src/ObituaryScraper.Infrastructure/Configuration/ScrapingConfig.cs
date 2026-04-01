namespace ObituaryScraper.Infrastructure.Configuration;

public class ScrapingConfig
{
    public List<ScrapingSourceConfig> Sources { get; set; } = new();
    public ScrapingDefaults Defaults { get; set; } = new();
}
