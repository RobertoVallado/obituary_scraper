using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using ObituaryScraper.Application.DTOs;
using ObituaryScraper.Application.Interfaces;
using ObituaryScraper.Infrastructure.Configuration;

namespace ObituaryScraper.Infrastructure.Parsing;

/// <summary>
/// Scraping strategy for SooToday obituaries list pages.
/// Uses HtmlAgilityPack with CSS-to-XPath conversion for dynamic selector support.
/// </summary>
public class SooTodayStrategy : IObituaryScrapingStrategy
{
    private readonly ILogger<SooTodayStrategy> _logger;

    public SooTodayStrategy(ILogger<SooTodayStrategy> logger)
    {
        _logger = logger;
    }

    public IEnumerable<ObituaryDto> ParseList(string html, object config)
    {
        if (config is not ScrapingSourceConfig sourceConfig)
            throw new ArgumentException("Config must be of type ScrapingSourceConfig", nameof(config));

        var doc = new HtmlDocument();
        doc.LoadHtml(html);

        var selectors = sourceConfig.Selectors;
        var baseUrl = sourceConfig.BaseUrl.TrimEnd('/');

        // Convert CSS selectors to XPath
        var itemXPath = CssSelectorHelper.ToXPath(selectors.Item);
        var titleXPath = CssSelectorHelper.ToXPath(selectors.Title);
        var summaryXPath = CssSelectorHelper.ToXPath(selectors.Summary);
        var dateXPath = CssSelectorHelper.ToXPath(selectors.Date);

        _logger.LogDebug("Item XPath: {XPath}", itemXPath);

        var items = doc.DocumentNode.SelectNodes(itemXPath);
        if (items == null || items.Count == 0)
        {
            _logger.LogWarning("No items found using selector '{Selector}' (XPath: {XPath})", selectors.Item, itemXPath);
            return Enumerable.Empty<ObituaryDto>();
        }

        var results = new List<ObituaryDto>();

        foreach (var item in items)
        {
            try
            {
                var dto = ParseItem(item, titleXPath, summaryXPath, dateXPath, baseUrl, selectors);
                if (dto != null)
                    results.Add(dto);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error parsing obituary item");
            }
        }

        return results;
    }

    private ObituaryDto? ParseItem(
        HtmlNode item,
        string titleXPath,
        string summaryXPath,
        string dateXPath,
        string baseUrl,
        SelectorConfig selectors)
    {
        string name = string.Empty;
        string summary = string.Empty;
        string url = string.Empty;
        DateTime postedDate = default;

        // Extract URL from the anchor's href (the item itself may be <a> or contain <a>)
        string? href = item.GetAttributeValue("href", null);
        if (string.IsNullOrEmpty(href))
        {
            var anchor = item.SelectSingleNode(".//a");
            href = anchor?.GetAttributeValue("href", null);
        }
        if (!string.IsNullOrEmpty(href))
        {
            url = href.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                ? href
                : $"{baseUrl}/{href.TrimStart('/')}";
        }

        if (string.IsNullOrEmpty(url))
        {
            _logger.LogDebug("Skipping item with no URL");
            return null;
        }

        // Extract title — try XPath first, then fall back to element name
        var titleNode = item.SelectSingleNode(titleXPath)
            ?? item.SelectSingleNode(".//" + selectors.Title.Split(' ').Last());
        if (titleNode != null)
            name = HtmlEntity.DeEntitize(titleNode.InnerText).Trim();

        // Extract summary
        var summaryNode = item.SelectSingleNode(summaryXPath);
        if (summaryNode != null)
            summary = HtmlEntity.DeEntitize(summaryNode.InnerText).Trim();

        // Extract date: try datetime attribute first, then inner text
        var dateNode = item.SelectSingleNode(dateXPath);
        if (dateNode != null)
        {
            var datetimeAttr = dateNode.GetAttributeValue("datetime", null);
            if (!string.IsNullOrEmpty(datetimeAttr))
            {
                DateTime.TryParse(datetimeAttr, out postedDate);
            }
            if (postedDate == default)
            {
                DateTime.TryParse(HtmlEntity.DeEntitize(dateNode.InnerText).Trim(), out postedDate);
            }
        }

        return new ObituaryDto
        {
            Name = name,
            Summary = summary,
            Url = url,
            PostedDate = postedDate
        };
    }
}
