using ObituaryScraper.Infrastructure.Configuration;
using ObituaryScraper.Infrastructure.Url;
using Xunit;

namespace ObituaryScraper.Tests.Unit;

public class UrlBuilderTests
{
    private readonly UrlBuilder _urlBuilder = new UrlBuilder();

    private static ScrapingSourceConfig CreateConfig(
        string baseUrl = "https://www.sootoday.com",
        string listPath = "obituaries",
        string paginationPattern = "page={page}")
    {
        return new ScrapingSourceConfig
        {
            BaseUrl = baseUrl,
            ListPath = listPath,
            PaginationPattern = paginationPattern,
            Name = "TestSource",
            StrategyKey = "SooToday"
        };
    }

    [Fact]
    public void Build_Page1_ReturnsBaseUrlWithListPath()
    {
        var config = CreateConfig();

        var url = _urlBuilder.Build(config, 1);

        Assert.Equal("https://www.sootoday.com/obituaries", url);
    }

    [Fact]
    public void Build_Page2_ReturnsPaginatedUrl()
    {
        var config = CreateConfig();

        var url = _urlBuilder.Build(config, 2);

        Assert.Equal("https://www.sootoday.com/obituaries?page=2", url);
    }

    [Fact]
    public void Build_Page10_ReturnsPaginatedUrl()
    {
        var config = CreateConfig();

        var url = _urlBuilder.Build(config, 10);

        Assert.Equal("https://www.sootoday.com/obituaries?page=10", url);
    }

    [Fact]
    public void Build_Page1_WithTrailingSlashOnBaseUrl_NormalizesUrl()
    {
        var config = CreateConfig(baseUrl: "https://www.sootoday.com/");

        var url = _urlBuilder.Build(config, 1);

        Assert.Equal("https://www.sootoday.com/obituaries", url);
    }

    [Fact]
    public void Build_Page1_WithLeadingSlashOnListPath_NormalizesUrl()
    {
        var config = CreateConfig(listPath: "/obituaries");

        var url = _urlBuilder.Build(config, 1);

        Assert.Equal("https://www.sootoday.com/obituaries", url);
    }

    [Fact]
    public void Build_Page3_WithCustomPaginationPattern()
    {
        var config = CreateConfig(paginationPattern: "p={page}&sort=date");

        var url = _urlBuilder.Build(config, 3);

        Assert.Equal("https://www.sootoday.com/obituaries?p=3&sort=date", url);
    }

    [Fact]
    public void Build_Page0_TreatedAsPage1()
    {
        var config = CreateConfig();

        var url = _urlBuilder.Build(config, 0);

        // Page 0 is <= 1, treated as page 1 (no pagination query string)
        Assert.Equal("https://www.sootoday.com/obituaries", url);
    }
}
