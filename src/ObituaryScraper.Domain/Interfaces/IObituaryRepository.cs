using ObituaryScraper.Domain.Entities;

namespace ObituaryScraper.Domain.Interfaces;

public interface IObituaryRepository
{
    Task<bool> ExistsAsync(string url);
    Task SaveManyAsync(IEnumerable<Obituary> obituaries);
    Task<IEnumerable<Obituary>> GetPagedAsync(int page, int pageSize);
    Task<int> GetTotalCountAsync();
}
