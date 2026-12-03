using System.Data;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.DataAccess.Repositories;

namespace PharmacyWarehouse.BusinessLogic.Services
{
    /// <summary>Аутентификация и управление пользователями (RBAC: Admin / Pharmacist).</summary>
    public class AuthService
    {
        public const string AdminRole = "Admin";
        public const string PharmacistRole = "Pharmacist";
        private const string AccessDenied = "Недостаточно прав: управлять пользователями может только администратор.";

        private readonly UserRepository _users;

        public AuthService(string connectionString) => _users = new UserRepository(connectionString);

        /// <summary>Проверка учётных данных. Возвращает пользователя или null; причина отказа — в message.</summary>
        public User Login(string login, string password, out string message)
        {
            if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            {
                message = "Введите логин и пароль.";
                return null;
            }

            DataRow row = _users.GetByLogin(login.Trim());
            if (row == null || !PasswordHasher.Verify(password, row["PasswordHash"].ToString(), row["Salt"].ToString()))
            {
                message = "Неверный логин или пароль.";
                return null;
            }

            if (Convert.ToInt32(row["IsActive"]) == 0)
            {
                message = "Учётная запись заблокирована. Обратитесь к администратору.";
                return null;
            }

            message = "Вход выполнен.";
            return new User
            {
                UserId = Convert.ToInt32(row["UserId"]),
                Login = row["Login"].ToString(),
                FullName = row["FullName"].ToString(),
                RoleName = row["RoleName"].ToString(),
                IsActive = true
            };
        }

        /// <summary>При первом запуске создаёт администратора admin / admin123 (пароль нужно сменить).</summary>
        public void EnsureDefaultAdmin()
        {
            if (_users.Count() > 0) return;
            var (hash, salt) = PasswordHasher.CreateHash("admin123");
            _users.Add("admin", hash, salt, "Администратор системы", AdminRole);
        }

        public DataTable GetUsers(User currentUser) => IsAdmin(currentUser) ? _users.GetAll() : new DataTable();

        public string CreateUser(User currentUser, string login, string password, string fullName, string roleName)
        {
            if (!IsAdmin(currentUser)) return AccessDenied;
            string error = ValidateUser(login, fullName, roleName);
            if (error != null) return error;
            if (string.IsNullOrEmpty(password) || password.Length < 6)
                return "Пароль должен содержать не менее 6 символов.";
            if (_users.LoginExists(login.Trim()))
                return $"Пользователь с логином «{login.Trim()}» уже существует.";

            var (hash, salt) = PasswordHasher.CreateHash(password);
            _users.Add(login.Trim(), hash, salt, fullName.Trim(), roleName);
            return "Пользователь успешно создан.";
        }

        /// <summary>Редактирование пользователя. Пустой newPassword — пароль не меняется.</summary>
        public string UpdateUser(User currentUser, int userId, string login, string fullName, string roleName, string newPassword)
        {
            if (!IsAdmin(currentUser)) return AccessDenied;
            string error = ValidateUser(login, fullName, roleName);
            if (error != null) return error;
            if (_users.LoginExists(login.Trim(), userId))
                return $"Пользователь с логином «{login.Trim()}» уже существует.";
            if (userId == currentUser.UserId && roleName != AdminRole)
                return "Нельзя снять роль администратора с самого себя.";

            _users.Update(userId, login.Trim(), fullName.Trim(), roleName);
            if (!string.IsNullOrEmpty(newPassword))
            {
                if (newPassword.Length < 6) return "Данные сохранены, но пароль не изменён: нужно не менее 6 символов.";
                var (hash, salt) = PasswordHasher.CreateHash(newPassword);
                _users.UpdatePassword(userId, hash, salt);
            }
            return "Данные пользователя успешно обновлены.";
        }

        /// <summary>Блокировка (isActive = false) или разблокировка учётной записи.</summary>
        public string SetActive(User currentUser, int userId, bool isActive)
        {
            if (!IsAdmin(currentUser)) return AccessDenied;
            if (userId == currentUser.UserId && !isActive) return "Нельзя заблокировать собственную учётную запись.";
            _users.SetActive(userId, isActive);
            return isActive ? "Пользователь успешно разблокирован." : "Пользователь успешно заблокирован.";
        }

        private static bool IsAdmin(User user) => user != null && user.RoleName == AdminRole;

        private static string ValidateUser(string login, string fullName, string roleName)
        {
            if (string.IsNullOrWhiteSpace(login)) return "Укажите логин.";
            if (string.IsNullOrWhiteSpace(fullName)) return "Укажите ФИО сотрудника.";
            if (roleName != AdminRole && roleName != PharmacistRole) return "Выберите роль пользователя.";
            return null;
        }
    }
}
