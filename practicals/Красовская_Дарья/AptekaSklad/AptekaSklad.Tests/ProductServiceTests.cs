using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;
using Xunit;

namespace AptekaSklad.Tests;

public class ProductServiceTests : TempDatabase
{
    private readonly ProductService _products;

    public ProductServiceTests() => _products = new ProductService(ConnectionString);

    [Fact]
    public void Validate_EmptyProduct_ReturnsAllErrors()
    {
        var errors = _products.Validate(new Product());

        Assert.Equal(3, errors.Count); // наименование, цена, форма выпуска
    }

    [Fact]
    public void Save_NegativePrice_NotSaved()
    {
        var result = _products.Save(new Product { Name = "Аспирин", DosageForm = "таблетки", Price = -5 });

        Assert.False(result.Success);
        Assert.Equal(0, _products.Search().Rows.Count);
    }

    [Fact]
    public void Save_ExistingProduct_UpdatesName()
    {
        var product = new Product { Name = "Цитрамон", DosageForm = "таблетки", Price = 45 };
        _products.Save(product);

        product.Name = "Цитрамон П";
        _products.Save(product);

        Assert.Equal("Цитрамон П", _products.Get(product.ProductId).Name);
    }

    [Fact]
    public void Delete_ProductWithBatch_Rejected()
    {
        var product = new Product { Name = "Но-шпа", DosageForm = "таблетки", Price = 150 };
        _products.Save(product);
        new StockService(ConnectionString).CreateBatch(product.ProductId, "NS-1", DateTime.Today.AddYears(1), out _);

        var result = _products.Delete(product.ProductId);

        Assert.False(result.Success);
        Assert.NotNull(_products.Get(product.ProductId));
    }
}
