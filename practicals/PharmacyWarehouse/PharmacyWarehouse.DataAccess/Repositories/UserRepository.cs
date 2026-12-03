using System.Data;

namespace PharmacyWarehouse.DataAccess.Repositories
{
    /// <summary>Доступ к таблицам Users и Roles.</summary>
    public class UserRepository
    {
        private readonly string _connectionString;

        public UserRepository(string connectionString) => _connectionString = connectionString;

        /// <summary>Запись пользователя с названием роли или null, если логин не найден.</summary>
        public DataRow GetByLogin(string login)
        {
            DataTable table = Db.Query(_connectionString, @"
                SELECT u.UserId, u.Login, u.PasswordHash, u.Salt, u.FullName, u.IsActive, r.RoleName
                FROM Users u JOIN Roles r ON r.RoleId = u.RoleId
                WHERE u.Login = @login", ("@login", login));
            return table.Rows.Count > 0 ? table.Rows[0] : null;
        }

        public DataTable GetAll() => Db.Query(_connectionString, @"
            SELECT u.UserId, u.Login, u.FullName, r.RoleName, u.IsActive
            FROM Users u JOIN Roles r ON r.RoleId = u.RoleId
            ORDER BY u.Login");

        public int Count() => Convert.ToInt32(Db.Scalar(_connectionString, "SELECT COUNT(*) FROM Users"));

        /// <summary>Есть ли другой пользователь с таким логином (exceptUserId — исключить себя при редактировании).</summary>
        public bool LoginExists(string login, int exceptUserId = 0) =>
            Convert.ToInt32(Db.Scalar(_connectionString,
                "SELECT COUNT(*) FROM Users WHERE Login = @login AND UserId <> @id",
                ("@login", login), ("@id", exceptUserId))) > 0;

        public int Add(string login, string passwordHash, string salt, string fullName, string roleName) =>
            Convert.ToInt32(Db.Scalar(_connectionString, @"
                INSERT INTO Users (Login, PasswordHash, Salt, FullName, RoleId)
                VALUES (@login, @hash, @salt, @name, (SELECT RoleId FROM Roles WHERE RoleName = @role));
                SELECT last_insert_rowid();",
                ("@login", login), ("@hash", passwordHash), ("@salt", salt), ("@name", fullName), ("@role", roleName)));

        public void Update(int userId, string login, string fullName, string roleName) =>
            Db.Execute(_connectionString, @"
                UPDATE Users SET Login = @login, FullName = @name,
                       RoleId = (SELECT RoleId FROM Roles WHERE RoleName = @role)
                WHERE UserId = @id",
                ("@login", login), ("@name", fullName), ("@role", roleName), ("@id", userId));

        public void UpdatePassword(int userId, string passwordHash, string salt) =>
            Db.Execute(_connectionString, "UPDATE Users SET PasswordHash = @hash, Salt = @salt WHERE UserId = @id",
                ("@hash", passwordHash), ("@salt", salt), ("@id", userId));

        public void SetActive(int userId, bool isActive) =>
            Db.Execute(_connectionString, "UPDATE Users SET IsActive = @active WHERE UserId = @id",
                ("@active", isActive ? 1 : 0), ("@id", userId));
    }
}
