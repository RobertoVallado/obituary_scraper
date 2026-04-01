using Microsoft.Extensions.Logging;
using ObituaryScraper.Application.Interfaces;

namespace ObituaryScraper.Infrastructure.Http;

/// <summary>
/// Fetches web pages using HttpClient with retry logic (3 attempts) and a 30-second timeout.
/// </summary>
public class HttpClientFetcher : IWebPageFetcher
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<HttpClientFetcher> _logger;
    private const int MaxRetries = 3;

    public HttpClientFetcher(HttpClient httpClient, ILogger<HttpClientFetcher> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<string> FetchAsync(string url)
    {
        Exception? lastException = null;

        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                _logger.LogDebug("Fetching URL (attempt {Attempt}/{Max}): {Url}", attempt, MaxRetries, url);
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();
                return await response.Content.ReadAsStringAsync();
            }
            catch (Exception ex) when (attempt < MaxRetries)
            {
                lastException = ex;
                _logger.LogWarning(ex, "Attempt {Attempt} failed for {Url}. Retrying...", attempt, url);
                await Task.Delay(TimeSpan.FromSeconds(attempt * 2)); // exponential backoff
            }
            catch (Exception ex)
            {
                lastException = ex;
                _logger.LogError(ex, "All {Max} attempts failed for {Url}", MaxRetries, url);
            }
        }

        throw new HttpRequestException($"Failed to fetch {url} after {MaxRetries} attempts.", lastException);
    }
}
