namespace CoreMeld.Domain.Models;

public class Component
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    /// <summary>Average price.</summary>
    public decimal Price { get; set; }
    public decimal? PriceMin { get; set; }
    public decimal? PriceMax { get; set; }
    /// <summary>Page of the part on the source site.</summary>
    public string? ProductUrl { get; set; }
    public string Brand { get; set; } = string.Empty;
    public string Color { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
}
