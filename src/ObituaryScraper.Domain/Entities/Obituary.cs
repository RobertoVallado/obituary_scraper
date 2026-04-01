namespace ObituaryScraper.Domain.Entities;

public class Obituary
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime PostedDate { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
