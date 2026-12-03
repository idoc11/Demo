using System.Data;
using System.Data.SQLite;

namespace PharmacyWarehouse.DataAccess
{
    /// <summary>Вспомогательные методы ADO.NET: все запросы параметризованы (защита от SQL-инъекций).</summary>
    internal static class Db
    {
        public static DataTable Query(string connectionString, string sql, params (string Name, object Value)[] parameters)
        {
            using var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using var cmd = CreateCommand(conn, sql, parameters);
            using var adapter = new SQLiteDataAdapter(cmd);
            var table = new DataTable();
            adapter.Fill(table);
            return table;
        }

        public static int Execute(string connectionString, string sql, params (string Name, object Value)[] parameters)
        {
            using var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using var cmd = CreateCommand(conn, sql, parameters);
            return cmd.ExecuteNonQuery();
        }

        public static object Scalar(string connectionString, string sql, params (string Name, object Value)[] parameters)
        {
            using var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using var cmd = CreateCommand(conn, sql, parameters);
            return cmd.ExecuteScalar();
        }

        private static SQLiteCommand CreateCommand(SQLiteConnection conn, string sql, (string Name, object Value)[] parameters)
        {
            var cmd = new SQLiteCommand(sql, conn);
            foreach (var (name, value) in parameters)
                cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
            return cmd;
        }
    }
}
