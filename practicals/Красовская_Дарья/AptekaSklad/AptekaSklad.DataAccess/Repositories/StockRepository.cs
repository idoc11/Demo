using System.Data;

namespace AptekaSklad.DataAccess.Repositories;

public class StockRepository
{
    private readonly string _connectionString;

    public StockRepository(string connectionString) => _connectionString = connectionString;

    public DataTable GetBatches(int productId) => SqliteHelper.GetTable(_connectionString, @"
        SELECT BatchId, BatchNumber, Quantity, ExpiryDate,
               BatchNumber || '  |  остаток ' || Quantity || '  |  годен до ' || ExpiryDate AS Display
        FROM Batches WHERE ProductId = @id
        ORDER BY ExpiryDate", new() { ["@id"] = productId });

    public bool BatchExists(int productId, string batchNumber) =>
        SqliteHelper.ScalarLong(_connectionString,
            "SELECT COUNT(*) FROM Batches WHERE ProductId = @pid AND BatchNumber = @num COLLATE NOCASE",
            new() { ["@pid"] = productId, ["@num"] = batchNumber }) > 0;

    public int InsertBatch(int productId, string batchNumber, string expiryIso) =>
        SqliteHelper.InsertAndGetId(_connectionString,
            "INSERT INTO Batches (ProductId, BatchNumber, Quantity, ExpiryDate) VALUES (@pid, @num, 0, @exp)",
            new() { ["@pid"] = productId, ["@num"] = batchNumber, ["@exp"] = expiryIso });

    public int GetQuantity(int batchId) =>
        (int)SqliteHelper.ScalarLong(_connectionString, "SELECT Quantity FROM Batches WHERE BatchId = @id",
            new() { ["@id"] = batchId });

    /// <summary>Остатки по партиям; DaysLeft — дней до окончания срока годности (для подсветки строк).</summary>
    public DataTable GetStockSummary() => SqliteHelper.GetTable(_connectionString, @"
        SELECT p.Name        AS [Товар],
               p.DosageForm  AS [Форма выпуска],
               b.BatchNumber AS [Серия],
               b.ExpiryDate  AS [Годен до],
               b.Quantity    AS [Остаток, шт.],
               p.Price       AS [Цена, руб.],
               ROUND(b.Quantity * p.Price, 2) AS [Стоимость, руб.],
               CAST(julianday(b.ExpiryDate) - julianday(date('now')) AS INTEGER) AS DaysLeft
        FROM Batches b INNER JOIN Products p ON p.ProductId = b.ProductId
        WHERE b.Quantity > 0
        ORDER BY b.ExpiryDate");

    /// <summary>Движение товара за период [from; to] включительно.</summary>
    public DataTable GetOperations(DateTime from, DateTime to) => SqliteHelper.GetTable(_connectionString, @"
        SELECT o.OperationDate AS [Дата и время],
               CASE o.OperationType WHEN 'IN' THEN 'Приход' ELSE 'Расход' END AS [Операция],
               p.Name AS [Товар], b.BatchNumber AS [Серия], o.Quantity AS [Кол-во],
               u.FullName AS [Сотрудник], o.Comment AS [Комментарий]
        FROM StockOperations o
        INNER JOIN Batches b  ON b.BatchId = o.BatchId
        INNER JOIN Products p ON p.ProductId = b.ProductId
        INNER JOIN Users u    ON u.UserId = o.UserId
        WHERE date(o.OperationDate) BETWEEN @from AND @to
        ORDER BY o.OperationId DESC",
        new() { ["@from"] = from.ToString("yyyy-MM-dd"), ["@to"] = to.ToString("yyyy-MM-dd") });
}
