using System.Data;
using System.Data.SQLite;
using PharmacyWarehouse.DataAccess.Repositories;

namespace PharmacyWarehouse.BusinessLogic.Services
{
    /// <summary>Партии и складские операции (разделы 5.2 и 5.4 методички).</summary>
    public class StockService
    {
        private readonly string _connectionString;
        private readonly StockRepository _stock;

        public StockService(string connectionString)
        {
            _connectionString = connectionString;
            _stock = new StockRepository(connectionString);
        }

        /// <summary>Оформление прихода (IN) или расхода (OUT) в одной транзакции: изменение остатка + запись в историю.</summary>
        public string RegisterOperation(int batchId, string type, int quantity, int userId, string comment = null)
        {
            if (quantity <= 0)
                return "Количество должно быть больше нуля.";

            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();
            using var transaction = conn.BeginTransaction();

            try
            {
                // Проверяем остаток для расхода
                if (type == "OUT")
                {
                    var checkCmd = new SQLiteCommand(
                        "SELECT Quantity FROM Batches WHERE BatchId = @id", conn, transaction);
                    checkCmd.Parameters.AddWithValue("@id", batchId);
                    int current = Convert.ToInt32(checkCmd.ExecuteScalar());

                    if (current < quantity)
                        return "Недостаточно товара в выбранной партии.";
                }

                // Обновляем остаток
                string updateSql = type == "IN"
                    ? "UPDATE Batches SET Quantity = Quantity + @q WHERE BatchId = @id"
                    : "UPDATE Batches SET Quantity = Quantity - @q WHERE BatchId = @id";

                var updateCmd = new SQLiteCommand(updateSql, conn, transaction);
                updateCmd.Parameters.AddWithValue("@q", quantity);
                updateCmd.Parameters.AddWithValue("@id", batchId);
                updateCmd.ExecuteNonQuery();

                // Записываем операцию
                var logCmd = new SQLiteCommand(
                    @"INSERT INTO StockOperations (BatchId, OperationType, Quantity, OperationDate, UserId, Comment)
                      VALUES (@bid, @type, @q, @date, @uid, @comment)", conn, transaction);
                logCmd.Parameters.AddWithValue("@bid", batchId);
                logCmd.Parameters.AddWithValue("@type", type);
                logCmd.Parameters.AddWithValue("@q", quantity);
                logCmd.Parameters.AddWithValue("@date", DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                logCmd.Parameters.AddWithValue("@uid", userId);
                logCmd.Parameters.AddWithValue("@comment", comment ?? "");
                logCmd.ExecuteNonQuery();

                transaction.Commit();
                return "Операция успешно выполнена.";
            }
            catch (Exception ex)
            {
                transaction.Rollback();
                return $"Ошибка: {ex.Message}";
            }
        }

        /// <summary>Партии с остатком, у которых срок годности истекает в ближайшие daysThreshold дней (уведомление).</summary>
        public List<string> GetExpiringBatches(int daysThreshold = 30)
        {
            var result = new List<string>();
            using var conn = new SQLiteConnection(_connectionString);
            conn.Open();

            var cmd = new SQLiteCommand(@"
                SELECT p.Name, b.BatchNumber, b.ExpiryDate
                FROM Batches b
                JOIN Products p ON p.ProductId = b.ProductId
                WHERE b.Quantity > 0
                  AND date(b.ExpiryDate) <= date('now', '+' || @days || ' days')
                ORDER BY b.ExpiryDate", conn);
            cmd.Parameters.AddWithValue("@days", daysThreshold);

            using var reader = cmd.ExecuteReader();
            while (reader.Read())
            {
                result.Add($"{reader["Name"]} (партия {reader["BatchNumber"]}) — до {reader["ExpiryDate"]}");
            }
            return result;
        }

        /// <summary>Новая партия товара (остаток 0, количество поступает операцией прихода).</summary>
        public string AddBatch(int productId, string batchNumber, DateTime expiryDate)
        {
            if (productId <= 0) return "Выберите товар.";
            if (string.IsNullOrWhiteSpace(batchNumber)) return "Укажите номер партии (серии).";
            if (_stock.BatchNumberExists(productId, batchNumber.Trim()))
                return $"Партия «{batchNumber.Trim()}» этого товара уже существует.";
            _stock.AddBatch(productId, batchNumber.Trim(), expiryDate.ToString("yyyy-MM-dd")); // ISO-дата (раздел 3.2)
            return "Партия успешно добавлена.";
        }

        public DataTable GetBatches(int productId) => _stock.GetBatchesByProduct(productId);

        public int GetBatchQuantity(int batchId) => _stock.GetBatchQuantity(batchId);

        public DataTable GetOperations() => _stock.GetOperations();
    }
}
