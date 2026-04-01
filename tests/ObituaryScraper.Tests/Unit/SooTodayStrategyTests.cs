using Microsoft.Extensions.Logging.Abstractions;
using ObituaryScraper.Infrastructure.Configuration;
using ObituaryScraper.Infrastructure.Parsing;
using Xunit;

namespace ObituaryScraper.Tests.Unit;

public class SooTodayStrategyTests
{
    private readonly SooTodayStrategy _strategy;
    private readonly ScrapingSourceConfig _config;

    public SooTodayStrategyTests()
    {
        _strategy = new SooTodayStrategy(NullLogger<SooTodayStrategy>.Instance);
        _config = new ScrapingSourceConfig
        {
            Name = "SooToday",
            BaseUrl = "https://www.sootoday.com",
            ListPath = "obituaries",
            PaginationPattern = "page={page}",
            StrategyKey = "SooToday",
            Selectors = new SelectorConfig
            {
                Item = "#category-items a.media",
                Title = "h2.media-heading",
                Summary = "div.media-intro",
                Date = "time"
            }
        };
    }

    private static string BuildMockHtml(int itemCount = 2) => $@"
<!DOCTYPE html>
<html>
<body>
  <div id=""category-items"">
    {string.Join("\n", Enumerable.Range(1, itemCount).Select(i => $@"
    <a class=""media"" href=""/obituaries/john-doe-{i}"">
      <h2 class=""media-heading"">John Doe {i}</h2>
      <div class=""media-intro"">Beloved husband and father {i}.</div>
      <time datetime=""2023-0{i}-15T00:00:00"">January {i}, 2023</time>
    </a>"))}
  </div>
</body>
</html>";

    [Fact]
    public void ParseList_WithValidHtml_ReturnsExpectedItems()
    {
        var html = BuildMockHtml(2);

        var results = _strategy.ParseList(html, _config).ToList();

        Assert.Equal(2, results.Count);
    }

    [Fact]
    public void ParseList_ExtractsName()
    {
        var html = BuildMockHtml(1);

        var result = _strategy.ParseList(html, _config).First();

        Assert.Equal("John Doe 1", result.Name);
    }

    [Fact]
    public void ParseList_ExtractsSummary()
    {
        var html = BuildMockHtml(1);

        var result = _strategy.ParseList(html, _config).First();

        Assert.Contains("Beloved husband", result.Summary);
    }

    [Fact]
    public void ParseList_ExtractsAbsoluteUrl_WhenRelativeHref()
    {
        var html = BuildMockHtml(1);

        var result = _strategy.ParseList(html, _config).First();

        Assert.StartsWith("https://www.sootoday.com", result.Url);
        Assert.Contains("/obituaries/john-doe-1", result.Url);
    }

    [Fact]
    public void ParseList_ParsesDateFromDatetimeAttribute()
    {
        var html = BuildMockHtml(1);

        var result = _strategy.ParseList(html, _config).First();

        Assert.Equal(2023, result.PostedDate.Year);
        Assert.Equal(1, result.PostedDate.Month);
        Assert.Equal(15, result.PostedDate.Day);
    }

    [Fact]
    public void ParseList_WithAbsoluteHref_DoesNotPrependBaseUrl()
    {
        var html = @"
<!DOCTYPE html>
<html><body>
  <div id=""category-items"">
    <a class=""media"" href=""https://www.sootoday.com/obituaries/jane-doe"">
      <h2 class=""media-heading"">Jane Doe</h2>
      <div class=""media-intro"">Summary text.</div>
      <time datetime=""2022-06-10T00:00:00"">June 10, 2022</time>
    </a>
  </div>
</body></html>";

        var result = _strategy.ParseList(html, _config).First();

        Assert.Equal("https://www.sootoday.com/obituaries/jane-doe", result.Url);
    }

    [Fact]
    public void ParseList_WithEmptyHtml_ReturnsEmptyCollection()
    {
        var html = "<html><body></body></html>";

        var results = _strategy.ParseList(html, _config).ToList();

        Assert.Empty(results);
    }

    [Fact]
    public void ParseList_WithNoItems_ReturnsEmptyCollection()
    {
        var html = @"<html><body><div id=""category-items""></div></body></html>";

        var results = _strategy.ParseList(html, _config).ToList();

        Assert.Empty(results);
    }

    [Fact]
    public void ParseList_FallsBackToInnerText_WhenNoDatetimeAttribute()
    {
        var html = @"
<!DOCTYPE html>
<html><body>
  <div id=""category-items"">
    <a class=""media"" href=""/obituaries/test"">
      <h2 class=""media-heading"">Test Person</h2>
      <div class=""media-intro"">Summary.</div>
      <time>March 5, 2022</time>
    </a>
  </div>
</body></html>";

        var result = _strategy.ParseList(html, _config).First();

        Assert.Equal(2022, result.PostedDate.Year);
        Assert.Equal(3, result.PostedDate.Month);
        Assert.Equal(5, result.PostedDate.Day);
    }

    [Fact]
    public void ParseList_ThrowsArgumentException_WhenConfigIsWrongType()
    {
        var html = "<html><body></body></html>";

        Assert.Throws<ArgumentException>(() =>
            _strategy.ParseList(html, "wrong config type").ToList());
    }
}
