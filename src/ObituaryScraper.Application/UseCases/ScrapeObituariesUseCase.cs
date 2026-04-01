using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObituaryScraper.Application.Interfaces;
using ObituaryScraper.Application.Requests;
using ObituaryScraper.Domain.Entities;
using ObituaryScraper.Domain.Interfaces;

namespace ObituaryScraper.Application.UseCases;

/// <summary>
/// Orchestrates the full scraping loop for a single source: paginate, parse, filter, deduplicate, and save.
/// </summary>
public class ScrapeObituariesUseCase
{
    private readonly ILogger<ScrapeObituariesUseCase> _logger;
    private readonly IObituaryRepository _repository;
    private readonly IWebPageFetcher _fetcher;

    // Infrastructure dependencies injected via object to avoid circular dependency between layers.
    // StrategyResolver and UrlBuilder live in Infrastructure; we accept them as their base types via
    // the Func/delegate approach so Application stays decoupled.
    private readonly Func<string, IObituaryScrapingStrategy> _strategyResolver;
    private readonly Func<object, int, string> _urlBuilder;
    private readonly object _scrapingConfig; // ScrapingConfig from Infrastructure, passed as object
    private readonly int _defaultDelayMs;

    public ScrapeObituariesUseCase(
        ILogger<ScrapeObituariesUseCase> logger,
        IObituaryRepository repository,
        IWebPageFetcher fetcher,
        Func<string, IObituaryScrapingStrategy> strategyResolver,
        Func<object, int, string> urlBuilder,
        object scrapingConfig,
        int defaultDelayMs)
    {
        _logger = logger;
        _repository = repository;
        _fetcher = fetcher;
        _strategyResolver = strategyResolver;
        _urlBuilder = urlBuilder;
        _scrapingConfig = scrapingConfig;
        _defaultDelayMs = defaultDelayMs;
    }

    public async Task ExecuteAsync(ScrapeRequest request, object sourceConfig, CancellationToken cancellationToken = default)
    {
        var strategy = _strategyResolver(GetStrategyKey(sourceConfig));

        int page = 1;
        int totalPagesProcessed = 0;
        int totalItemsScraped = 0;
        int totalItemsSaved = 0;
        int totalDuplicates = 0;
        var seenUrls = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        _logger.LogInformation("Starting scrape for source '{SourceName}' FromDate={FromDate} ToDate={ToDate}",
            request.SourceName, request.FromDate, request.ToDate);

        while (!cancellationToken.IsCancellationRequested)
        {
            string pageUrl;
            try
            {
                pageUrl = _urlBuilder(sourceConfig, page);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to build URL for source '{SourceName}' page {Page}", request.SourceName, page);
                break;
            }

            string html;
            try
            {
                _logger.LogInformation("Fetching page {Page}: {Url}", page, pageUrl);
                html = await _fetcher.FetchAsync(pageUrl);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching page {Page} for source '{SourceName}'", page, request.SourceName);
                break;
            }

            List<Domain.Entities.Obituary> toSave = new();
            bool stopConditionMet = false;

            try
            {
                var items = strategy.ParseList(html, sourceConfig).ToList();
                _logger.LogInformation("Page {Page}: parsed {Count} items", page, items.Count);
                totalItemsScraped += items.Count;

                if (items.Count == 0)
                {
                    _logger.LogInformation("No items found on page {Page}. Stopping.", page);
                    break;
                }

                foreach (var item in items)
                {
                    // Upper bound: skip items newer than ToDate
                    if (request.ToDate.HasValue && item.PostedDate > request.ToDate.Value)
                    {
                        _logger.LogDebug("Skipping '{Name}' posted {Date} — newer than ToDate {ToDate}",
                            item.Name, item.PostedDate, request.ToDate);
                        continue;
                    }

                    // Lower bound: stop when older than FromDate
                    if (request.StopWhenOlderThanFromDate && request.FromDate.HasValue
                        && item.PostedDate < request.FromDate.Value)
                    {
                        _logger.LogInformation(
                            "Stop condition triggered: item '{Name}' posted {Date} is older than FromDate {FromDate}",
                            item.Name, item.PostedDate, request.FromDate);
                        stopConditionMet = true;
                        break;
                    }

                    // Duplicate check: in-memory first, then DB
                    if (seenUrls.Contains(item.Url))
                    {
                        totalDuplicates++;
                        _logger.LogDebug("Duplicate detected (in-memory): {Url}", item.Url);
                        if (request.StopWhenDuplicateFound)
                        {
                            _logger.LogInformation("Stop condition triggered: duplicate found in memory for {Url}", item.Url);
                            stopConditionMet = true;
                            break;
                        }
                        continue;
                    }

                    bool existsInDb = await _repository.ExistsAsync(item.Url);
                    if (existsInDb)
                    {
                        totalDuplicates++;
                        seenUrls.Add(item.Url);
                        _logger.LogDebug("Duplicate detected (DB): {Url}", item.Url);
                        if (request.StopWhenDuplicateFound)
                        {
                            _logger.LogInformation("Stop condition triggered: duplicate found in DB for {Url}", item.Url);
                            stopConditionMet = true;
                            break;
                        }
                        continue;
                    }

                    seenUrls.Add(item.Url);
                    toSave.Add(new Domain.Entities.Obituary
                    {
                        Name = item.Name,
                        Summary = item.Summary,
                        Url = item.Url,
                        PostedDate = item.PostedDate,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                if (toSave.Count > 0)
                {
                    await _repository.SaveManyAsync(toSave);
                    totalItemsSaved += toSave.Count;
                    _logger.LogInformation("Page {Page}: saved {Count} new obituaries", page, toSave.Count);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing page {Page} for source '{SourceName}'", page, request.SourceName);
            }

            totalPagesProcessed++;

            if (stopConditionMet)
            {
                _logger.LogInformation("Stop condition met. Ending scrape for '{SourceName}'.", request.SourceName);
                break;
            }

            page++;

            if (_defaultDelayMs > 0)
            {
                await Task.Delay(_defaultDelayMs, cancellationToken);
            }
        }

        _logger.LogInformation(
            "Scrape complete for '{SourceName}': pages={Pages}, scraped={Scraped}, saved={Saved}, duplicates={Duplicates}",
            request.SourceName, totalPagesProcessed, totalItemsScraped, totalItemsSaved, totalDuplicates);
    }

    private static string GetStrategyKey(object sourceConfig)
    {
        var prop = sourceConfig.GetType().GetProperty("StrategyKey");
        return prop?.GetValue(sourceConfig)?.ToString() ?? string.Empty;
    }
}
