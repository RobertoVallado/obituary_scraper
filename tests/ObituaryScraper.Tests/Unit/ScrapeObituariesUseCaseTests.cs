using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using ObituaryScraper.Application.DTOs;
using ObituaryScraper.Application.Interfaces;
using ObituaryScraper.Application.Requests;
using ObituaryScraper.Application.UseCases;
using ObituaryScraper.Domain.Entities;
using ObituaryScraper.Domain.Interfaces;
using ObituaryScraper.Infrastructure.Configuration;
using Xunit;

namespace ObituaryScraper.Tests.Unit;

public class ScrapeObituariesUseCaseTests
{
    private readonly Mock<IObituaryRepository> _repoMock;
    private readonly Mock<IWebPageFetcher> _fetcherMock;
    private readonly Mock<IObituaryScrapingStrategy> _strategyMock;
    private readonly ScrapingSourceConfig _sourceConfig;

    public ScrapeObituariesUseCaseTests()
    {
        _repoMock = new Mock<IObituaryRepository>();
        _fetcherMock = new Mock<IWebPageFetcher>();
        _strategyMock = new Mock<IObituaryScrapingStrategy>();

        _sourceConfig = new ScrapingSourceConfig
        {
            Name = "TestSource",
            BaseUrl = "https://example.com",
            ListPath = "obituaries",
            PaginationPattern = "page={page}",
            StrategyKey = "TestStrategy",
            Selectors = new SelectorConfig()
        };

        // Default: fetcher returns dummy HTML
        _fetcherMock.Setup(f => f.FetchAsync(It.IsAny<string>()))
            .ReturnsAsync("<html></html>");

        // Default: strategy returns empty list (stops pagination)
        _strategyMock.Setup(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(Enumerable.Empty<ObituaryDto>());

        // Default: nothing exists in DB
        _repoMock.Setup(r => r.ExistsAsync(It.IsAny<string>()))
            .ReturnsAsync(false);

        // Default: SaveManyAsync does nothing
        _repoMock.Setup(r => r.SaveManyAsync(It.IsAny<IEnumerable<Obituary>>()))
            .Returns(Task.CompletedTask);
    }

    private ScrapeObituariesUseCase CreateUseCase(int delayMs = 0)
    {
        return new ScrapeObituariesUseCase(
            NullLogger<ScrapeObituariesUseCase>.Instance,
            _repoMock.Object,
            _fetcherMock.Object,
            key => _strategyMock.Object,
            (config, page) =>
            {
                var sc = (ScrapingSourceConfig)config;
                return page <= 1
                    ? $"{sc.BaseUrl}/{sc.ListPath}"
                    : $"{sc.BaseUrl}/{sc.ListPath}?page={page}";
            },
            new ScrapingConfig(),
            delayMs);
    }

    private static ObituaryDto MakeDto(string name = "John Doe", string url = "https://example.com/obit/1",
        DateTime? postedDate = null)
    {
        return new ObituaryDto
        {
            Name = name,
            Summary = "Summary text",
            Url = url,
            PostedDate = postedDate ?? new DateTime(2022, 6, 1)
        };
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoItemsOnFirstPage_StopsImmediately()
    {
        _strategyMock.Setup(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(Enumerable.Empty<ObituaryDto>());

        var useCase = CreateUseCase();
        var request = new ScrapeRequest { SourceName = "TestSource" };

        await useCase.ExecuteAsync(request, _sourceConfig);

        _fetcherMock.Verify(f => f.FetchAsync(It.IsAny<string>()), Times.Once);
        _repoMock.Verify(r => r.SaveManyAsync(It.IsAny<IEnumerable<Obituary>>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_SavesNewItems()
    {
        var items = new[] { MakeDto("Person A", "https://example.com/a") };
        _strategyMock.SetupSequence(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(items)
            .Returns(Enumerable.Empty<ObituaryDto>()); // stop on page 2

        var useCase = CreateUseCase();
        var request = new ScrapeRequest { SourceName = "TestSource" };

        await useCase.ExecuteAsync(request, _sourceConfig);

        _repoMock.Verify(r => r.SaveManyAsync(It.Is<IEnumerable<Obituary>>(
            list => list.Any(o => o.Url == "https://example.com/a"))), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_SkipsDuplicateUrls_InMemory()
    {
        var items = new[]
        {
            MakeDto("Person A", "https://example.com/a"),
            MakeDto("Person A Duplicate", "https://example.com/a") // same URL
        };
        _strategyMock.SetupSequence(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(items)
            .Returns(Enumerable.Empty<ObituaryDto>());

        var useCase = CreateUseCase();
        var request = new ScrapeRequest { SourceName = "TestSource", StopWhenDuplicateFound = false };

        await useCase.ExecuteAsync(request, _sourceConfig);

        // SaveManyAsync should only be called with 1 unique obituary
        _repoMock.Verify(r => r.SaveManyAsync(It.Is<IEnumerable<Obituary>>(
            list => list.Count() == 1)), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_StopsWhenDuplicateFound_AndFlagIsTrue()
    {
        var dto = MakeDto("Person A", "https://example.com/a");
        _strategyMock.Setup(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(new[] { dto });

        // Second call to ExistsAsync returns true (DB duplicate)
        _repoMock.SetupSequence(r => r.ExistsAsync("https://example.com/a"))
            .ReturnsAsync(false)  // page 1: new
            .ReturnsAsync(true);  // page 2: duplicate

        var useCase = CreateUseCase();
        var request = new ScrapeRequest
        {
            SourceName = "TestSource",
            StopWhenDuplicateFound = true
        };

        await useCase.ExecuteAsync(request, _sourceConfig);

        // Should stop after finding duplicate on page 2
        _fetcherMock.Verify(f => f.FetchAsync(It.IsAny<string>()), Times.Exactly(2));
    }

    [Fact]
    public async Task ExecuteAsync_StopsWhenItemOlderThanFromDate()
    {
        var fromDate = new DateTime(2022, 1, 1);
        var oldItem = MakeDto("Old Person", "https://example.com/old",
            postedDate: new DateTime(2021, 6, 1)); // older than fromDate

        _strategyMock.Setup(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(new[] { oldItem });

        var useCase = CreateUseCase();
        var request = new ScrapeRequest
        {
            SourceName = "TestSource",
            FromDate = fromDate,
            StopWhenOlderThanFromDate = true
        };

        await useCase.ExecuteAsync(request, _sourceConfig);

        // The old item should not be saved
        _repoMock.Verify(r => r.SaveManyAsync(It.IsAny<IEnumerable<Obituary>>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_SkipsItemsNewerThanToDate()
    {
        var toDate = new DateTime(2022, 1, 1);
        var newItem = MakeDto("New Person", "https://example.com/new",
            postedDate: new DateTime(2023, 6, 1)); // newer than toDate
        var validItem = MakeDto("Valid Person", "https://example.com/valid",
            postedDate: new DateTime(2021, 6, 1)); // within range

        _strategyMock.SetupSequence(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(new[] { newItem, validItem })
            .Returns(Enumerable.Empty<ObituaryDto>());

        var useCase = CreateUseCase();
        var request = new ScrapeRequest
        {
            SourceName = "TestSource",
            ToDate = toDate
        };

        await useCase.ExecuteAsync(request, _sourceConfig);

        // Only the validItem should be saved (newItem skipped, ToDate filter)
        _repoMock.Verify(r => r.SaveManyAsync(It.Is<IEnumerable<Obituary>>(
            list => list.Any(o => o.Url == "https://example.com/valid") &&
                    list.All(o => o.Url != "https://example.com/new"))), Times.Once);
    }

    [Fact]
    public async Task ExecuteAsync_ChecksDbForDuplicates()
    {
        var dto = MakeDto("DB Dupe", "https://example.com/dupe");
        _strategyMock.SetupSequence(s => s.ParseList(It.IsAny<string>(), It.IsAny<object>()))
            .Returns(new[] { dto })
            .Returns(Enumerable.Empty<ObituaryDto>());

        _repoMock.Setup(r => r.ExistsAsync("https://example.com/dupe"))
            .ReturnsAsync(true); // already in DB

        var useCase = CreateUseCase();
        var request = new ScrapeRequest { SourceName = "TestSource", StopWhenDuplicateFound = false };

        await useCase.ExecuteAsync(request, _sourceConfig);

        _repoMock.Verify(r => r.SaveManyAsync(It.IsAny<IEnumerable<Obituary>>()), Times.Never);
    }

    [Fact]
    public async Task ExecuteAsync_ContinuesOnPageError()
    {
        // Fetcher fails on page 1
        _fetcherMock.Setup(f => f.FetchAsync(It.IsAny<string>()))
            .ThrowsAsync(new HttpRequestException("Connection failed"));

        var useCase = CreateUseCase();
        var request = new ScrapeRequest { SourceName = "TestSource" };

        // Should not throw
        await useCase.ExecuteAsync(request, _sourceConfig);

        _repoMock.Verify(r => r.SaveManyAsync(It.IsAny<IEnumerable<Obituary>>()), Times.Never);
    }
}
