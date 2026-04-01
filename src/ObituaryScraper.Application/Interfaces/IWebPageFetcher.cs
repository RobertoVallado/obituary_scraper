namespace ObituaryScraper.Application.Interfaces;

public interface IWebPageFetcher
{
    Task<string> FetchAsync(string url);
}
