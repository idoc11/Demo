using System.Data;

namespace AptekaSklad.DataAccess.Repositories;

public class UserRepository
{
    private readonly string _connectionString;

    public UserRepository(string connectionString) => _connectionString = connectionString;

    private const string SelectUsers = @"
        SELECT u.UserId, u.Login, u.FullName, r.RoleName, u.IsActive, u.PasswordHash, u.Salt
        FROM Users u INNER JOIN Roles r ON r.RoleId = u.RoleId";

    public DataRow FindByLogin(string login)
    {
        var table = SqliteHelper.GetTable(_connectionString, SelectUsers + " WHERE u.Login = @login COLLATE NOCASE",
            new() { ["@login"] = login });
        return table.Rows.Count == 0 ? null : table.Rows[0];
    }

    /// <summary>Список для таблицы на форме (без хеша и соли).</summary>
    public DataTable GetList() => SqliteHelper.GetTable(_connectionString, @"
        SELECT u.UserId, u.Login, u.FullName, r.RoleName, u.IsActive
        FROM Users u INNER JOIN Roles r ON r.RoleId = u.RoleId
        ORDER BY u.FullName");

    public bool HasAny() => SqliteHelper.ScalarLong(_connectionString, "SELECT EXISTS (SELECT 1 FROM Users)") == 1;

    public bool IsLoginTaken(string login, int ignoreUserId = 0) =>
        SqliteHelper.ScalarLong(_connectionString,
            "SELECT COUNT(*) FROM Users WHERE Login = @login COLLATE NOCASE AND UserId <> @ignore",
            new() { ["@login"] = login, ["@ignore"] = ignoreUserId }) > 0;

    public int Insert(string login, string hash, string salt, string fullName, string roleName, bool isActive = true) =>
        SqliteHelper.InsertAndGetId(_connectionString, @"
            INSERT INTO Users (Login, PasswordHash, Salt, FullName, RoleId, IsActive)
            SELECT @login, @hash, @salt, @fullName, RoleId, @active FROM Roles WHERE RoleName = @role",
            new()
            {
                ["@login"] = login, ["@hash"] = hash, ["@salt"] = salt,
                ["@fullName"] = fullName, ["@role"] = roleName, ["@active"] = isActive ? 1 : 0
            });

    public void Update(int userId, string login, string fullName, string roleName, bool isActive) =>
        SqliteHelper.NonQuery(_connectionString, @"
            UPDATE Users
            SET Login = @login, FullName = @fullName, IsActive = @active,
                RoleId = (SELECT RoleId FROM Roles WHERE RoleName = @role)
            WHERE UserId = @id",
            new()
            {
                ["@login"] = login, ["@fullName"] = fullName, ["@active"] = isActive ? 1 : 0,
                ["@role"] = roleName, ["@id"] = userId
            });

    public void ChangePassword(int userId, string hash, string salt) =>
        SqliteHelper.NonQuery(_connectionString, "UPDATE Users SET PasswordHash = @hash, Salt = @salt WHERE UserId = @id",
            new() { ["@hash"] = hash, ["@salt"] = salt, ["@id"] = userId });
}
