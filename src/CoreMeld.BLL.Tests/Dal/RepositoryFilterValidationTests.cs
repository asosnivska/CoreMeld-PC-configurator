using CoreMeld.DAL.InMemory;
using CoreMeld.DAL.Repositories;

namespace CoreMeld.BLL.Tests.Dal;

/// <summary>
/// Rules of RepositoryQueryHelper.ValidateCommonFilters (#74). The same check runs in
/// every SQL repository, in ComponentRepository.GetFilteredAsync and in the in-memory filters.
/// </summary>
public class RepositoryFilterValidationTests
{
    [Theory]
    [InlineData(-0.01)]
    [InlineData(-1000)]
    public void ValidateCommonFilters_NegativeMinPrice_Throws(double minPrice)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RepositoryQueryHelper.ValidateCommonFilters((decimal)minPrice, null, null));
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(-1000)]
    public void ValidateCommonFilters_NegativeMaxPrice_Throws(double maxPrice)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RepositoryQueryHelper.ValidateCommonFilters(null, (decimal)maxPrice, null));
    }

    [Fact]
    public void ValidateCommonFilters_MinPriceGreaterThanMaxPrice_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => RepositoryQueryHelper.ValidateCommonFilters(5000m, 1000m, null));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void ValidateCommonFilters_LimitNotPositive_Throws(int limit)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => RepositoryQueryHelper.ValidateCommonFilters(null, null, limit));
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData(0.0, 0.0, 1)]
    [InlineData(1000.0, 1000.0, null)]
    [InlineData(1000.0, 5000.0, 10)]
    public void ValidateCommonFilters_ValidValues_DoesNotThrow(double? minPrice, double? maxPrice, int? limit)
    {
        var exception = Record.Exception(() => RepositoryQueryHelper.ValidateCommonFilters(
            (decimal?)minPrice, (decimal?)maxPrice, limit));

        Assert.Null(exception);
    }

    [Fact]
    public async Task InMemoryRepository_InvalidFilter_Throws()
    {
        var repository = new InMemoryCpuRepository();

        await Assert.ThrowsAsync<ArgumentException>(
            () => repository.GetByFilterAsync(minPrice: 5000m, maxPrice: 1000m));
    }
}
