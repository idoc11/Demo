using System.Data;

namespace PharmacyWarehouse.DataAccess.Repositories
{
    /// <summary>Доступ к таблицам Batches и StockOperations.</summary>
    public class StockRepository
    {
        private readonly string _connectionString;

        public StockRepository(string connectionString) => _connectionString = connectionString;

        public DataTable GetBatchesByProduct(int productId) => Db.Query(_connectionString, @"
            SELECT BatchId, BatchNumber, Quantity, ExpiryDate
            FROM Batches WHERE ProductId = @id ORDER BY ExpiryDate", ("@id", productId));

        public bool BatchNumberExists(int productId, string batchNumber) =>
            Convert.ToInt32(Db.Scalar(_connectionString,
                "SELECT COUNT(*) FROM Batches WHERE ProductId = @pid AND BatchNumber = @num",
                ("@pid", productId), ("@num", batchNumber))) > 0;

        public int AddBatch(int productId, string batchNumber, string expiryDateIso) =>
            Convert.ToInt32(Db.Scalar(_connectionString, @"
                INSERT INTO Batches (ProductId, BatchNumber, Quantity, ExpiryDate) VALUES (@pid, @num, 0, @exp);
                SELECT last_insert_rowid();",
                ("@pid", productId), ("@num", batchNumber), ("@exp", expiryDateIso)));

        public int GetBatchQuantity(int batchId) =>
            Convert.ToInt32(Db.Scalar(_connectionString, "SELECT Quantity FROM Batches WHERE BatchId = @id", ("@id", batchId)));

        /// <summary>Сводка остатков по партиям (для отчёта и экспорта в Excel).</summary>
        public DataTable GetStockSummary() => Db.Query(_connectionString, @"
            SELECT p.Name AS [Товар], p.DosageForm AS [Форма выпуска], b.BatchNumber AS [Партия],
                   b.ExpiryDate AS [Срок годности], b.Quantity AS [Остаток],
                   p.Price AS [Цена], ROUND(b.Quantity * p.Price, 2) AS [Сумма]
            FROM Batches b JOIN Products p ON p.ProductId = b.ProductId
            ORDER BY p.Name, b.ExpiryDate");

        /// <summary>История операций прихода/расхода.</summary>
        public DataTable GetOperations() => Db.Query(_connectionString, @"
            SELECT o.OperationDate AS [Дата], CASE o.OperationType WHEN 'IN' THEN 'Приход' ELSE 'Расход' END AS [Тип],
                   p.Name AS [Товар], b.BatchNumber AS [Партия], o.Quantity AS [Количество],
                   u.FullName AS [Сотрудник], o.Comment AS [Комментарий]
            FROM StockOperations o
            JOIN Batches b ON b.BatchId = o.BatchId
            JOIN Products p ON p.ProductId = b.ProductId
            JOIN Users u ON u.UserId = o.UserId
            ORDER BY o.OperationDate DESC, o.OperationId DESC");
    }
}
