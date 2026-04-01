using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using ObituaryScraper.Application.Interfaces;
using ObituaryScraper.Application.UseCases;
using ObituaryScraper.Domain.Interfaces;
using ObituaryScraper.Infrastructure.Configuration;
using ObituaryScraper.Infrastructure.Http;
using ObituaryScraper.Infrastructure.Parsing;
using ObituaryScraper.Infrastructure.Persistence;
using ObituaryScraper.Infrastructure.Url;
using ObituaryScraper.Worker;

var host = Host.CreateDefaultBuilder(args)
    .ConfigureServices((context, services) =>
    {
        var configuration = context.Configuration;

        // Bind ScrapingConfig from appsettings.json
        services.Configure<ScrapingConfig>(configuration.GetSection("Scraping"));

        // EF Core / SQLite
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found. Set it via user secrets.");
        services.AddDbContext<ObituaryDbContext>(options =>
            options.UseSqlServer(connectionString));

        // Repository
        services.AddScoped<IObituaryRepository, ObituaryRepository>();

        // HTTP client with timeout and User-Agent
        services.AddHttpClient<HttpClientFetcher>(client =>
        {
            client.Timeout = TimeSpan.FromSeconds(30);
            client.DefaultRequestHeaders.UserAgent.ParseAdd(
                "Mozilla/5.0 (compatible; ObituaryScraper/1.0; +https://github.com/obituary-scraper)");
        });
        services.AddScoped<IWebPageFetcher, HttpClientFetcher>();

        // Scraping strategies
        services.AddScoped<SooTodayStrategy>();

        // Strategy resolver — maps strategy keys to implementations
        services.AddScoped<StrategyResolver>(sp =>
        {
            var strategies = new List<KeyValuePair<string, IObituaryScrapingStrategy>>
            {
                new KeyValuePair<string, IObituaryScrapingStrategy>(
                    "SooToday",
                    sp.GetRequiredService<SooTodayStrategy>())
            };
            return new StrategyResolver(strategies);
        });

        // URL builder
        services.AddSingleton<UrlBuilder>();

        // Use case — wires up delegates so Application layer stays dependency-free from Infrastructure
        services.AddScoped<ScrapeObituariesUseCase>(sp =>
        {
            var logger = sp.GetRequiredService<ILogger<ScrapeObituariesUseCase>>();
            var repository = sp.GetRequiredService<IObituaryRepository>();
            var fetcher = sp.GetRequiredService<IWebPageFetcher>();
            var strategyResolver = sp.GetRequiredService<StrategyResolver>();
            var urlBuilder = sp.GetRequiredService<UrlBuilder>();
            var scrapingConfig = sp.GetRequiredService<IOptions<ScrapingConfig>>().Value;
            var delayMs = scrapingConfig.Defaults?.DelayMs ?? 1000;

            return new ScrapeObituariesUseCase(
                logger,
                repository,
                fetcher,
                key => strategyResolver.Resolve(key),
                (sourceConfig, page) =>
                {
                    var typedConfig = (ScrapingSourceConfig)sourceConfig;
                    return urlBuilder.Build(typedConfig, page);
                },
                scrapingConfig,
                delayMs);
        });

        // Background worker
        services.AddHostedService<Worker>();
    })
    .Build();

await host.RunAsync();
