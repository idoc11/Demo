using System.Data;
using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.DataAccess.Repositories;

namespace AptekaSklad.BusinessLogic.Services;

public class AuthService
{
    public const int MinPasswordLength = 6;
    private readonly UserRepository _repository;

    public AuthService(string connectionString) => _repository = new UserRepository(connectionString);

    public OperationResult SignIn(string login, string password, out User user)
    {
        user = null;
        if (string.IsNullOrWhiteSpace(login) || string.IsNullOrEmpty(password))
            return OperationResult.Fail("Заполните поля «Логин» и «Пароль».");

        DataRow row = _repository.FindByLogin(login.Trim());
        bool passwordOk = row != null &&
                          PasswordHasher.Verify(password, (string)row["PasswordHash"], (string)row["Salt"]);
        if (!passwordOk)
            return OperationResult.Fail("Логин или пароль указаны неверно. Проверьте раскладку и Caps Lock.");

        if (Convert.ToInt64(row["IsActive"]) == 0)
            return OperationResult.Fail("Учётная запись отключена. Для восстановления доступа обратитесь к администратору.");

        user = ToUser(row);
        return OperationResult.Ok($"Добро пожаловать, {user.FullName}!");
    }

    /// <summary>Первый запуск: создаётся учётная запись администратора, если пользователей ещё нет.</summary>
    public bool CreateFirstAdminIfNeeded(string login, string password)
    {
        if (_repository.HasAny()) return false;
        var (hash, salt) = PasswordHasher.CreateHash(password);
        _repository.Insert(login, hash, salt, "Администратор", User.AdminRole);
        return true;
    }

    public DataTable GetUserList(User actor) =>
        actor?.IsAdmin == true ? _repository.GetList() : throw new UnauthorizedAccessException("Нет прав на просмотр пользователей.");

    public OperationResult Register(User actor, User newUser, string password)
    {
        var check = CheckAdminAndFields(actor, newUser);
        if (check != null) return check;
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
            return OperationResult.Fail($"Пароль должен быть не короче {MinPasswordLength} символов.");
        if (_repository.IsLoginTaken(newUser.Login.Trim()))
            return OperationResult.Fail($"Логин «{newUser.Login.Trim()}» уже занят. Придумайте другой.");

        var (hash, salt) = PasswordHasher.CreateHash(password);
        newUser.UserId = _repository.Insert(newUser.Login.Trim(), hash, salt, newUser.FullName.Trim(), newUser.RoleName, newUser.IsActive);
        return OperationResult.Ok("Сотрудник добавлен.");
    }

    /// <summary>Изменение данных, роли и активности. Пустой newPassword — пароль прежний.</summary>
    public OperationResult Edit(User actor, User user, string newPassword)
    {
        var check = CheckAdminAndFields(actor, user);
        if (check != null) return check;
        if (user.UserId == actor.UserId && (!user.IsActive || !user.IsAdmin))
            return OperationResult.Fail("Нельзя отключить себя или снять с себя роль администратора.");
        if (_repository.IsLoginTaken(user.Login.Trim(), user.UserId))
            return OperationResult.Fail($"Логин «{user.Login.Trim()}» уже занят другим сотрудником.");
        if (!string.IsNullOrEmpty(newPassword) && newPassword.Length < MinPasswordLength)
            return OperationResult.Fail($"Новый пароль должен быть не короче {MinPasswordLength} символов.");

        _repository.Update(user.UserId, user.Login.Trim(), user.FullName.Trim(), user.RoleName, user.IsActive);
        if (!string.IsNullOrEmpty(newPassword))
        {
            var (hash, salt) = PasswordHasher.CreateHash(newPassword);
            _repository.ChangePassword(user.UserId, hash, salt);
        }
        return OperationResult.Ok("Изменения сохранены.");
    }

    private static OperationResult CheckAdminAndFields(User actor, User user)
    {
        if (actor == null || !actor.IsAdmin)
            return OperationResult.Fail("Действие доступно только администратору.");
        if (string.IsNullOrWhiteSpace(user.Login)) return OperationResult.Fail("Введите логин.");
        if (string.IsNullOrWhiteSpace(user.FullName)) return OperationResult.Fail("Введите ФИО сотрудника.");
        if (user.RoleName != User.AdminRole && user.RoleName != User.PharmacistRole)
            return OperationResult.Fail("Выберите роль.");
        return null;
    }

    private static User ToUser(DataRow row) => new()
    {
        UserId = Convert.ToInt32(row["UserId"]),
        Login = (string)row["Login"],
        FullName = (string)row["FullName"],
        RoleName = (string)row["RoleName"],
        IsActive = Convert.ToInt64(row["IsActive"]) == 1
    };
}
