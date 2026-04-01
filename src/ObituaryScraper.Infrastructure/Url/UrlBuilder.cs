using ObituaryScraper.Infrastructure.Configuration;

namespace ObituaryScraper.Infrastructure.Url;

/// <summary>
/// Builds paginated URLs for a scraping source.
/// Page 1: {BaseUrl}/{ListPath}
/// Page N: {BaseUrl}/{ListPath}?{PaginationPattern with {page} replaced by N}
/// </summary>
public class UrlBuilder
{
    public string Build(ScrapingSourceConfig source, int page)
    {
        var baseUrl = source.BaseUrl.TrimEnd('/');
        var listPath = source.ListPath.Trim('/');

        if (page <= 1)
            return $"{baseUrl}/{listPath}";

        var pagination = source.PaginationPattern.Replace("{page}", page.ToString());
        return $"{baseUrl}/{listPath}?{pagination}";
    }
}
