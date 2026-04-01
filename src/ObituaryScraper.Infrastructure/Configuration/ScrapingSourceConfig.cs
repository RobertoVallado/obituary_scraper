namespace ObituaryScraper.Infrastructure.Configuration;

public class ScrapingSourceConfig
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string ListPath { get; set; } = string.Empty;
    public string PaginationPattern { get; set; } = string.Empty;
    public string StrategyKey { get; set; } = string.Empty;
    public SelectorConfig Selectors { get; set; } = new();
}
