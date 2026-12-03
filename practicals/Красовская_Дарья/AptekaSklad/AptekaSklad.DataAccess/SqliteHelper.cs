using System.Data;
using System.Data.SQLite;

namespace AptekaSklad.DataAccess;

/// <summary>Обёртка над ADO.NET. Значения передаются только через параметры команды.</summary>
internal static class SqliteHelper
{
    public static DataTable GetTable(string connectionString, string sql, Dictionary<string, object> parameters = null)
    {
        using var connection = new SQLiteConnection(connectionString);
        connection.Open();
        using var command = Prepare(connection, sql, parameters);
        using var adapter = new SQLiteDataAdapter(command);
        var table = new DataTable();
        adapter.Fill(table);
        return table;
    }

    public static int NonQuery(string connectionString, string sql, Dictionary<string, object> parameters = null)
    {
        using var connection = new SQLiteConnection(connectionString);
        connection.Open();
        using var command = Prepare(connection, sql, parameters);
        return command.ExecuteNonQuery();
    }

    public static long ScalarLong(string connectionString, string sql, Dictionary<string, object> parameters = null)
    {
        using var connection = new SQLiteConnection(connectionString);
        connection.Open();
        using var command = Prepare(connection, sql, parameters);
        object value = command.ExecuteScalar();
        return value == null || value == DBNull.Value ? 0 : Convert.ToInt64(value);
    }

    /// <summary>INSERT и возврат ключа новой строки.</summary>
    public static int InsertAndGetId(string connectionString, string insertSql, Dictionary<string, object> parameters)
    {
        using var connection = new SQLiteConnection(connectionString);
        connection.Open();
        using var command = Prepare(connection, insertSql, parameters);
        command.ExecuteNonQuery();
        return (int)connection.LastInsertRowId;
    }

    private static SQLiteCommand Prepare(SQLiteConnection connection, string sql, Dictionary<string, object> parameters)
    {
        var command = connection.CreateCommand();
        command.CommandText = sql;
        if (parameters != null)
        {
            foreach (var pair in parameters)
                command.Parameters.AddWithValue(pair.Key, pair.Value ?? DBNull.Value);
        }
        return command;
    }
}
