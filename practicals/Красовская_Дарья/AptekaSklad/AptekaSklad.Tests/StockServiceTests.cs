using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;
using Xunit;

namespace AptekaSklad.Tests;

public class StockServiceTests : TempDatabase
{
    private readonly StockService _stock;
    private readonly int _productId;
    private readonly int _batchId;

    public StockServiceTests()
    {
        var product = new Product { Name = "Нурофен 200 мг", DosageForm = "таблетки", Price = 210 };
        new ProductService(ConnectionString).Save(product);
        _productId = product.ProductId;

        _stock = new StockService(ConnectionString);
        _stock.CreateBatch(_productId, "N-2026-01", DateTime.Today.AddMonths(18), out _batchId);
        _stock.RegisterOperation(_batchId, StockService.Income, 10, Admin.UserId, "начальный остаток");
    }

    [Fact]
    public void RegisterOperation_ZeroQuantity_ReturnsError()
    {
        string result = _stock.RegisterOperation(_batchId, StockService.Income, 0, Admin.UserId);

        Assert.Contains("больше нуля", result);
    }

    [Fact]
    public void RegisterOperation_OutMoreThanStock_ReturnsInsufficientError()
    {
        string result = _stock.RegisterOperation(_batchId, StockService.Outcome, 20, Admin.UserId);

        Assert.Contains("Недостаточно", result);
        Assert.Equal(10, _stock.GetQuantity(_batchId));
    }

    [Fact]
    public void RegisterOperation_OutWholeStock_LeavesZero()
    {
        _stock.RegisterOperation(_batchId, StockService.Outcome, 10, Admin.UserId);

        Assert.Equal(0, _stock.GetQuantity(_batchId));
    }

    [Theory]
    [InlineData(new[] { 5 }, new int[0], 15)]
    [InlineData(new[] { 5, 5 }, new[] { 7 }, 13)]
    [InlineData(new int[0], new[] { 3, 3, 4 }, 0)]
    public void RegisterOperation_Sequence_GivesCorrectBalance(int[] incomes, int[] outcomes, int expected)
    {
        foreach (int q in incomes) _stock.RegisterOperation(_batchId, StockService.Income, q, Admin.UserId);
        foreach (int q in outcomes) _stock.RegisterOperation(_batchId, StockService.Outcome, q, Admin.UserId);

        Assert.Equal(expected, _stock.GetQuantity(_batchId));
    }

    [Fact]
    public void GetExpiringBatches_OnlyBatchWithin30Days()
    {
        _stock.CreateBatch(_productId, "N-SOON", DateTime.Today.AddDays(12), out int soonBatch);
        _stock.RegisterOperation(soonBatch, StockService.Income, 4, Admin.UserId);

        var expiring = _stock.GetExpiringBatches(30);

        Assert.Single(expiring);
        Assert.Contains("N-SOON", expiring[0]);
    }

    [Fact]
    public void CreateBatch_ExpiredDate_Rejected()
    {
        var result = _stock.CreateBatch(_productId, "OLD-1", DateTime.Today.AddDays(-1), out _);

        Assert.False(result.Success);
    }
}
