using System.Data;
using System.Data.SQLite;
using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.DataAccess.Repositories;

namespace AptekaSklad.BusinessLogic.Services;

public class StockService
{
    public const string Income = "IN";
    public const string Outcome = "OUT";

    private readonly string _connectionString;
    private readonly StockRepository _repository;

    public StockService(string connectionString)
    {
        _connectionString = connectionString;
        _repository = new StockRepository(connectionString);
    }

    /// <summary>Приход/расход по партии (раздел 5.2): изменение остатка и запись в журнал в одной транзакции.</summary>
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

    /// <summary>Список партий с истекающим сроком годности для уведомления (раздел 5.4).</summary>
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

    public OperationResult CreateBatch(int productId, string batchNumber, DateTime expiryDate, out int batchId)
    {
        batchId = 0;
        if (productId <= 0) return OperationResult.Fail("Сначала выберите товар.");
        if (string.IsNullOrWhiteSpace(batchNumber)) return OperationResult.Fail("Укажите номер серии партии.");
        if (expiryDate.Date <= DateTime.Today)
            return OperationResult.Fail("Срок годности новой партии уже истёк — такую партию принимать нельзя.");
        if (_repository.BatchExists(productId, batchNumber.Trim()))
            return OperationResult.Fail($"Серия «{batchNumber.Trim()}» уже есть у этого товара.");

        batchId = _repository.InsertBatch(productId, batchNumber.Trim(), expiryDate.ToString("yyyy-MM-dd"));
        return OperationResult.Ok("Партия создана. Оформите по ней приход.");
    }

    public DataTable GetBatches(int productId) => _repository.GetBatches(productId);

    public int GetQuantity(int batchId) => _repository.GetQuantity(batchId);
}
