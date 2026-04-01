using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using ObituaryScraper.Domain.Entities;
using ObituaryScraper.Domain.Interfaces;

namespace ObituaryScraper.Web.Pages;

public class IndexModel : PageModel
{
    private readonly IObituaryRepository _repository;
    private const int PageSize = 25;

    public IndexModel(IObituaryRepository repository)
    {
        _repository = repository;
    }

    public IEnumerable<Obituary> Obituaries { get; private set; } = Enumerable.Empty<Obituary>();
    public int TotalCount { get; private set; }
    public int TotalPages { get; private set; }
    public int CurrentPage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int page = 1)
    {
        CurrentPage = Math.Max(1, page);
        TotalCount = await _repository.GetTotalCountAsync();
        TotalPages = Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
        CurrentPage = Math.Min(CurrentPage, TotalPages);

        Obituaries = await _repository.GetPagedAsync(CurrentPage, PageSize);
        return Page();
    }
}
