using System.Data.SQLite;
using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;
using AptekaSklad.DataAccess;

namespace AptekaSklad.Tests;

/// <summary>
/// Каждый тест получает новый файл БД во временной папке.
/// База ":memory:" не подходит: сервисы открывают собственные подключения, а такая база живёт внутри одного.
/// </summary>
public abstract class TempDatabase : IDisposable
{
    protected readonly string ConnectionString;
    protected readonly User Admin;
    private readonly string _file;

    protected TempDatabase()
    {
        _file = Path.Combine(Path.GetTempPath(), $"apteka_{Guid.NewGuid():N}.sqlite");
        ConnectionString = DatabaseInitializer.ConnectionStringFor(_file);
        DatabaseInitializer.EnsureCreated(ConnectionString);

        var auth = new AuthService(ConnectionString);
        auth.CreateFirstAdminIfNeeded("admin", "Admin#2026");
        auth.SignIn("admin", "Admin#2026", out Admin);
    }

    public void Dispose()
    {
        SQLiteConnection.ClearAllPools();
        GC.Collect();
        GC.WaitForPendingFinalizers();
        if (File.Exists(_file))
        {
            try { File.Delete(_file); } catch (IOException) { }
        }
        GC.SuppressFinalize(this);
    }
}
