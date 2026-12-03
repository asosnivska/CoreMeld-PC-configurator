using System.Text;
using CoreMeld.Domain.Models;
using Npgsql;

namespace CoreMeld.DAL.Repositories;

internal static class RepositoryQueryHelper
{
    public static void PopulateComponent(Component component, NpgsqlDataReader reader)
    {
        component.Id = reader.GetInt32(0);
        component.Name = reader.GetString(1);
        component.Price = reader.GetDecimal(2);
        component.Brand = reader.GetString(3);
        component.Color = reader.IsDBNull(4) ? string.Empty : reader.GetString(4);
        component.ImageUrl = reader.IsDBNull(5) ? string.Empty : reader.GetString(5);
        component.CategoryId = reader.GetInt32(6);

        // Read by name: these columns come last, after the category-specific ones.
        var priceMin = reader.GetOrdinal("price_min");
        var priceMax = reader.GetOrdinal("price_max");
        var productUrl = reader.GetOrdinal("product_url");
        component.PriceMin = reader.IsDBNull(priceMin) ? null : reader.GetDecimal(priceMin);
        component.PriceMax = reader.IsDBNull(priceMax) ? null : reader.GetDecimal(priceMax);
        component.ProductUrl = reader.IsDBNull(productUrl) ? null : reader.GetString(productUrl);
    }

    public static void ApplyCommonFilters(
        StringBuilder sql,
        NpgsqlCommand command,
        decimal? minPrice,
        decimal? maxPrice,
        IEnumerable<string>? brands,
        string? nameContains,
        int? limit)
    {
        ValidateCommonFilters(minPrice, maxPrice, limit);

        if (minPrice.HasValue)
        {
            sql.Append(" AND c.price >= @minPrice");
            command.Parameters.AddWithValue("minPrice", minPrice.Value);
        }

        if (maxPrice.HasValue)
        {
            sql.Append(" AND c.price <= @maxPrice");
            command.Parameters.AddWithValue("maxPrice", maxPrice.Value);
        }

        if (brands != null)
        {
            var brandList = brands.Where(b => !string.IsNullOrWhiteSpace(b))
                                  .Select(b => b.ToLowerInvariant())
                                  .ToArray();
            if (brandList.Length > 0)
            {
                sql.Append(" AND LOWER(c.brand) = ANY(@brands)");
                command.Parameters.AddWithValue("brands", brandList);
            }
        }

        if (!string.IsNullOrWhiteSpace(nameContains))
        {
            sql.Append(" AND c.name ILIKE @nameContains");
            command.Parameters.AddWithValue("nameContains", $"%{nameContains.Trim()}%");
        }

        // Stable order, so LIMIT always returns the same rows.
        sql.Append(" ORDER BY c.price ASC, c.id ASC");

        if (limit.HasValue)
        {
            sql.Append(" LIMIT @limit");
            command.Parameters.AddWithValue("limit", limit.Value);
        }
    }

    /// <summary>
    /// Rejects filter values that make no sense. Shared with the in-memory repositories.
    /// </summary>
    public static void ValidateCommonFilters(decimal? minPrice, decimal? maxPrice, int? limit)
    {
        if (minPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(minPrice), minPrice, "Minimum price cannot be negative.");

        if (maxPrice < 0)
            throw new ArgumentOutOfRangeException(nameof(maxPrice), maxPrice, "Maximum price cannot be negative.");

        if (minPrice > maxPrice)
            throw new ArgumentException($"Minimum price ({minPrice}) is greater than maximum price ({maxPrice}).", nameof(minPrice));

        if (limit <= 0)
            throw new ArgumentOutOfRangeException(nameof(limit), limit, "Limit must be greater than 0.");
    }
}

