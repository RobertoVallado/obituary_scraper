namespace ObituaryScraper.Application.DTOs;

public class ObituaryDto
{
    public string Name { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public DateTime PostedDate { get; set; }
}
