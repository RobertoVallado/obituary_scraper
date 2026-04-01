using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ObituaryScraper.Domain.Entities;
using ObituaryScraper.Domain.Interfaces;

namespace ObituaryScraper.Infrastructure.Persistence;

public class ObituaryRepository : IObituaryRepository
{
    private readonly ObituaryDbContext _dbContext;
    private readonly ILogger<ObituaryRepository> _logger;

    public ObituaryRepository(ObituaryDbContext dbContext, ILogger<ObituaryRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<bool> ExistsAsync(string url)
    {
        return await _dbContext.Obituaries
            .AnyAsync(o => o.Url == url);
    }

    public async Task SaveManyAsync(IEnumerable<Obituary> obituaries)
    {
        var obituaryList = obituaries.ToList();
        if (obituaryList.Count == 0)
            return;

        // Filter out any URLs that already exist in the database
        var urls = obituaryList.Select(o => o.Url).ToList();
        var existingUrlsList = await _dbContext.Obituaries
            .Where(o => urls.Contains(o.Url))
            .Select(o => o.Url)
            .ToListAsync();
        var existingUrls = existingUrlsList.ToHashSet(StringComparer.OrdinalIgnoreCase);

        var newObituaries = obituaryList
            .Where(o => !existingUrls.Contains(o.Url))
            .ToList();

        if (newObituaries.Count == 0)
        {
            _logger.LogInformation("All {Count} obituaries already exist in database, skipping.", obituaryList.Count);
            return;
        }

        if (newObituaries.Count < obituaryList.Count)
        {
            _logger.LogInformation("Filtered out {Skipped} existing obituaries, inserting {New} new.",
                obituaryList.Count - newObituaries.Count, newObituaries.Count);
        }

        await _dbContext.Obituaries.AddRangeAsync(newObituaries);
        await _dbContext.SaveChangesAsync();

        _logger.LogInformation("Saved {Count} obituaries to database.", newObituaries.Count);
    }

    public async Task<IEnumerable<Obituary>> GetPagedAsync(int page, int pageSize)
    {
        return await _dbContext.Obituaries
            .OrderByDescending(o => o.PostedDate)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();
    }

    public async Task<int> GetTotalCountAsync()
    {
        return await _dbContext.Obituaries.CountAsync();
    }
}
