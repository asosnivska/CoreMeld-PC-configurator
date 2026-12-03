using CoreMeld.Domain.Enums;
using CoreMeld.Domain.Models;

namespace CoreMeld.BLL.DTO;

public record ComponentDto(
        int Id,
        ComponentCategory Category,
        string Name,
        string Brand,
        decimal Price,
        string? ImageUrl,
        IReadOnlyList<CharacteristicDto> Characteristics,
        decimal? PriceMin = null,
        decimal? PriceMax = null,
        string? ProductUrl = null
    );