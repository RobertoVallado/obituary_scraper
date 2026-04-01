using ObituaryScraper.Application.Interfaces;

namespace ObituaryScraper.Infrastructure.Parsing;

/// <summary>
/// Resolves an IObituaryScrapingStrategy implementation by its strategy key string.
/// </summary>
public class StrategyResolver
{
    private readonly IReadOnlyDictionary<string, IObituaryScrapingStrategy> _strategies;

    public StrategyResolver(IEnumerable<KeyValuePair<string, IObituaryScrapingStrategy>> strategies)
    {
        _strategies = strategies.ToDictionary(
            kvp => kvp.Key,
            kvp => kvp.Value,
            StringComparer.OrdinalIgnoreCase);
    }

    public IObituaryScrapingStrategy Resolve(string strategyKey)
    {
        if (_strategies.TryGetValue(strategyKey, out var strategy))
            return strategy;

        throw new KeyNotFoundException(
            $"No scraping strategy registered for key '{strategyKey}'. " +
            $"Available keys: {string.Join(", ", _strategies.Keys)}");
    }
}
