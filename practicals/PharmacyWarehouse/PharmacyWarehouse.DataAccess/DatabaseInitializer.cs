using System.Data.SQLite;

namespace PharmacyWarehouse.DataAccess
{
    /// <summary>Создание схемы базы данных SQLite (раздел 3.1 методички) и заполнение справочника ролей.</summary>
    public static class DatabaseInitializer
    {
        /// <summary>Строка подключения к файлу БД. Foreign Keys=True включает проверку внешних ключей.</summary>
        public static string BuildConnectionString(string dbPath) =>
            $"Data Source={dbPath};Version=3;Foreign Keys=True;";

        public static void Initialize(string connectionString)
        {
            using var conn = new SQLiteConnection(connectionString);
            conn.Open();
            using var cmd = new SQLiteCommand(SchemaSql, conn);
            cmd.ExecuteNonQuery();
        }

        // IF NOT EXISTS — чтобы схема не пересоздавалась при каждом запуске программы
        private const string SchemaSql = @"
-- Пользователи и роли
CREATE TABLE IF NOT EXISTS Roles (
    RoleId   INTEGER PRIMARY KEY AUTOINCREMENT,
    RoleName TEXT NOT NULL UNIQUE  -- 'Admin', 'Pharmacist'
);

CREATE TABLE IF NOT EXISTS Users (
    UserId       INTEGER PRIMARY KEY AUTOINCREMENT,
    Login        TEXT NOT NULL UNIQUE,
    PasswordHash TEXT NOT NULL,
    Salt         TEXT NOT NULL,
    FullName     TEXT NOT NULL,
    RoleId       INTEGER NOT NULL,
    IsActive     INTEGER NOT NULL DEFAULT 1, -- 1 = активен
    FOREIGN KEY (RoleId) REFERENCES Roles(RoleId)
);

-- Товары
CREATE TABLE IF NOT EXISTS Products (
    ProductId          INTEGER PRIMARY KEY AUTOINCREMENT,
    Name               TEXT NOT NULL,
    ActiveIngredient   TEXT,              -- действующее вещество
    Manufacturer       TEXT,
    DosageForm         TEXT,              -- форма выпуска (таблетки, ампулы...)
    Price              REAL NOT NULL,
    RequiresPrescription INTEGER NOT NULL DEFAULT 0 -- 0/1
);

-- Партии (каждая поставка — отдельная партия)
CREATE TABLE IF NOT EXISTS Batches (
    BatchId       INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductId     INTEGER NOT NULL,
    BatchNumber   TEXT NOT NULL,          -- номер серии
    Quantity      INTEGER NOT NULL DEFAULT 0, -- текущий остаток в партии
    ExpiryDate    TEXT NOT NULL,          -- ISO-дата: '2026-12-31'
    FOREIGN KEY (ProductId) REFERENCES Products(ProductId)
);

-- История операций (приход/расход)
CREATE TABLE IF NOT EXISTS StockOperations (
    OperationId   INTEGER PRIMARY KEY AUTOINCREMENT,
    BatchId       INTEGER NOT NULL,
    OperationType TEXT NOT NULL CHECK (OperationType IN ('IN', 'OUT')),
    Quantity      INTEGER NOT NULL CHECK (Quantity > 0),
    OperationDate TEXT NOT NULL,          -- ISO-дата и время
    UserId        INTEGER NOT NULL,       -- кто выполнил операцию
    Comment       TEXT,
    FOREIGN KEY (BatchId) REFERENCES Batches(BatchId),
    FOREIGN KEY (UserId) REFERENCES Users(UserId)
);

-- Справочник ролей
INSERT OR IGNORE INTO Roles (RoleName) VALUES ('Admin'), ('Pharmacist');
";
    }
}
