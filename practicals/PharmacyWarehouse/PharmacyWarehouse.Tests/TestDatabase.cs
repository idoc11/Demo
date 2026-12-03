using System.Data.SQLite;
using PharmacyWarehouse.DataAccess;

namespace PharmacyWarehouse.Tests
{
    /// <summary>
    /// Временная БД для тестов. Используется отдельный файл, а не ":memory:":
    /// каждый сервис открывает своё подключение, а база в памяти живёт только внутри одного подключения.
    /// </summary>
    public sealed class TestDatabase : IDisposable
    {
        public string FilePath { get; }
        public string ConnectionString { get; }

        public TestDatabase()
        {
            FilePath = Path.Combine(Path.GetTempPath(), $"pharmacy_test_{Guid.NewGuid():N}.db");
            ConnectionString = DatabaseInitializer.BuildConnectionString(FilePath);
            DatabaseInitializer.Initialize(ConnectionString);
        }

        public void Dispose()
        {
            SQLiteConnection.ClearAllPools(); // освобождаем файл перед удалением
            GC.Collect();
            GC.WaitForPendingFinalizers();
            try { File.Delete(FilePath); } catch (IOException) { /* временный файл удалит ОС */ }
        }
    }
}
