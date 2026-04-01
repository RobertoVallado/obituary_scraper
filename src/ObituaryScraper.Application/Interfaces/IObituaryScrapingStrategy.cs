using ObituaryScraper.Application.DTOs;

namespace ObituaryScraper.Application.Interfaces;

public interface IObituaryScrapingStrategy
{
    IEnumerable<ObituaryDto> ParseList(string html, object config);
}
