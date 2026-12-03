using System.Data.SQLite;

namespace AptekaSklad.DataAccess;

/// <summary>Создаёт файл базы и таблицы (схема из раздела 3.1 методички), заполняет справочник ролей.</summary>
public static class DatabaseInitializer
{
    public static string ConnectionStringFor(string databaseFile)
    {
        var builder = new SQLiteConnectionStringBuilder
        {
            DataSource = databaseFile,
            Version = 3,
            ForeignKeys = true // SQLite по умолчанию не проверяет внешние ключи
        };
        return builder.ToString();
    }

    public static void EnsureCreated(string connectionString)
    {
        using var connection = new SQLiteConnection(connectionString);
        connection.Open();
        using var transaction = connection.BeginTransaction();
        foreach (string statement in Statements)
        {
            using var command = new SQLiteCommand(statement, connection, transaction);
            command.ExecuteNonQuery();
        }
        transaction.Commit();
    }

    private static readonly string[] Statements =
    {
        @"CREATE TABLE IF NOT EXISTS Roles (
            RoleId   INTEGER PRIMARY KEY AUTOINCREMENT,
            RoleName TEXT NOT NULL UNIQUE)",

        @"CREATE TABLE IF NOT EXISTS Users (
            UserId       INTEGER PRIMARY KEY AUTOINCREMENT,
            Login        TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL,
            Salt         TEXT NOT NULL,
            FullName     TEXT NOT NULL,
            RoleId       INTEGER NOT NULL,
            IsActive     INTEGER NOT NULL DEFAULT 1,
            FOREIGN KEY (RoleId) REFERENCES Roles(RoleId))",

        @"CREATE TABLE IF NOT EXISTS Products (
            ProductId            INTEGER PRIMARY KEY AUTOINCREMENT,
            Name                 TEXT NOT NULL,
            ActiveIngredient     TEXT,
            Manufacturer         TEXT,
            DosageForm           TEXT,
            Price                REAL NOT NULL,
            RequiresPrescription INTEGER NOT NULL DEFAULT 0)",

        @"CREATE TABLE IF NOT EXISTS Batches (
            BatchId     INTEGER PRIMARY KEY AUTOINCREMENT,
            ProductId   INTEGER NOT NULL,
            BatchNumber TEXT NOT NULL,
            Quantity    INTEGER NOT NULL DEFAULT 0,
            ExpiryDate  TEXT NOT NULL,
            FOREIGN KEY (ProductId) REFERENCES Products(ProductId))",

        @"CREATE TABLE IF NOT EXISTS StockOperations (
            OperationId   INTEGER PRIMARY KEY AUTOINCREMENT,
            BatchId       INTEGER NOT NULL,
            OperationType TEXT NOT NULL CHECK (OperationType IN ('IN', 'OUT')),
            Quantity      INTEGER NOT NULL CHECK (Quantity > 0),
            OperationDate TEXT NOT NULL,
            UserId        INTEGER NOT NULL,
            Comment       TEXT,
            FOREIGN KEY (BatchId) REFERENCES Batches(BatchId),
            FOREIGN KEY (UserId) REFERENCES Users(UserId))",

        "INSERT OR IGNORE INTO Roles (RoleName) VALUES ('Admin')",
        "INSERT OR IGNORE INTO Roles (RoleName) VALUES ('Pharmacist')"
    };
}
