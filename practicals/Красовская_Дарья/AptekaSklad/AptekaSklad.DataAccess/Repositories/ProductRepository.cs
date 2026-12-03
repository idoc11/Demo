using System.Data;

namespace AptekaSklad.DataAccess.Repositories;

public class ProductRepository
{
    private readonly string _connectionString;

    public ProductRepository(string connectionString) => _connectionString = connectionString;

    /// <summary>Товары с суммарным остатком по всем партиям; filter — часть названия, вещества или производителя.</summary>
    public DataTable GetList(string filter = null) => SqliteHelper.GetTable(_connectionString, @"
        SELECT p.ProductId, p.Name, p.ActiveIngredient, p.Manufacturer, p.DosageForm, p.Price,
               p.RequiresPrescription, IFNULL(SUM(b.Quantity), 0) AS TotalQuantity
        FROM Products p
        LEFT JOIN Batches b ON b.ProductId = p.ProductId
        WHERE @filter = ''
           OR p.Name LIKE @pattern OR p.ActiveIngredient LIKE @pattern OR p.Manufacturer LIKE @pattern
        GROUP BY p.ProductId
        ORDER BY p.Name",
        new() { ["@filter"] = filter?.Trim() ?? "", ["@pattern"] = $"%{filter?.Trim()}%" });

    public DataRow GetById(int productId)
    {
        var table = SqliteHelper.GetTable(_connectionString, "SELECT * FROM Products WHERE ProductId = @id",
            new() { ["@id"] = productId });
        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    public int Insert(string name, string ingredient, string manufacturer, string form, double price, bool prescription) =>
        SqliteHelper.InsertAndGetId(_connectionString, @"
            INSERT INTO Products (Name, ActiveIngredient, Manufacturer, DosageForm, Price, RequiresPrescription)
            VALUES (@name, @ingredient, @manufacturer, @form, @price, @rx)",
            Params(name, ingredient, manufacturer, form, price, prescription));

    public void Update(int productId, string name, string ingredient, string manufacturer, string form, double price, bool prescription)
    {
        var parameters = Params(name, ingredient, manufacturer, form, price, prescription);
        parameters["@id"] = productId;
        SqliteHelper.NonQuery(_connectionString, @"
            UPDATE Products SET Name = @name, ActiveIngredient = @ingredient, Manufacturer = @manufacturer,
                   DosageForm = @form, Price = @price, RequiresPrescription = @rx
            WHERE ProductId = @id", parameters);
    }

    public void Remove(int productId) =>
        SqliteHelper.NonQuery(_connectionString, "DELETE FROM Products WHERE ProductId = @id", new() { ["@id"] = productId });

    public bool IsUsedInBatches(int productId) =>
        SqliteHelper.ScalarLong(_connectionString, "SELECT COUNT(*) FROM Batches WHERE ProductId = @id",
            new() { ["@id"] = productId }) > 0;

    private static Dictionary<string, object> Params(string name, string ingredient, string manufacturer, string form,
                                                      double price, bool prescription) => new()
    {
        ["@name"] = name, ["@ingredient"] = ingredient, ["@manufacturer"] = manufacturer,
        ["@form"] = form, ["@price"] = price, ["@rx"] = prescription ? 1 : 0
    };
}
