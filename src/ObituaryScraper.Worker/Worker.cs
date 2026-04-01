using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObituaryScraper.Application.Requests;
using ObituaryScraper.Application.UseCases;
using ObituaryScraper.Infrastructure.Configuration;
using ObituaryScraper.Infrastructure.Persistence;

namespace ObituaryScraper.Worker;

public class Worker : BackgroundService
{
    private readonly ILogger<Worker> _logger;
    private readonly ScrapingConfig _scrapingConfig;
    private readonly IServiceScopeFactory _scopeFactory;

    public Worker(
        ILogger<Worker> logger,
        IOptions<ScrapingConfig> scrapingConfig,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scrapingConfig = scrapingConfig.Value;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("ObituaryScraper Worker starting.");

        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ObituaryDbContext>();
        var useCase = scope.ServiceProvider.GetRequiredService<ScrapeObituariesUseCase>();

        // Ensure database schema exists
        _logger.LogInformation("Ensuring database is created/migrated...");
        await dbContext.Database.EnsureCreatedAsync(stoppingToken);
        _logger.LogInformation("Database ready.");

        var sources = _scrapingConfig.Sources;
        var defaults = _scrapingConfig.Defaults;

        if (sources == null || sources.Count == 0)
        {
            _logger.LogWarning("No scraping sources configured. Exiting.");
            return;
        }

        foreach (var source in sources)
        {
            if (stoppingToken.IsCancellationRequested)
                break;

            _logger.LogInformation("Processing source: {SourceName}", source.Name);

            var request = new ScrapeRequest
            {
                SourceName = source.Name,
                FromDate = defaults.StopConditions?.FromDate,
                ToDate = null,
                StopWhenOlderThanFromDate = defaults.StopConditions?.StopWhenOlderThanFromDate ?? true,
                StopWhenDuplicateFound = defaults.StopConditions?.StopWhenDuplicateFound ?? true
            };

            try
            {
                await useCase.ExecuteAsync(request, source, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Unhandled error scraping source '{SourceName}'", source.Name);
            }
        }

        _logger.LogInformation("ObituaryScraper Worker finished all sources.");
    }
}
