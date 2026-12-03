using NUnit.Framework;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.Tests
{
    [TestFixture]
    public class AuthServiceTests
    {
        private TestDatabase _db;
        private AuthService _service;
        private User _admin;

        [SetUp]
        public void Setup()
        {
            _db = new TestDatabase();
            _service = new AuthService(_db.ConnectionString);
            _service.EnsureDefaultAdmin();
            _admin = _service.Login("admin", "admin123", out _);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        [Test]
        public void PasswordHasher_Verify_AcceptsCorrectAndRejectsWrongPassword()
        {
            var (hash, salt) = PasswordHasher.CreateHash("secret1");

            Assert.That(PasswordHasher.Verify("secret1", hash, salt), Is.True);
            Assert.That(PasswordHasher.Verify("secret2", hash, salt), Is.False);
        }

        [Test]
        public void Login_WrongPassword_ReturnsNull()
        {
            User user = _service.Login("admin", "wrong", out string message);

            Assert.That(user, Is.Null);
            Assert.That(message, Does.Contain("Неверный логин или пароль"));
        }

        [Test]
        public void Login_BlockedUser_ReturnsNull()
        {
            _service.CreateUser(_admin, "ivanova", "pharm123", "Иванова А. П.", AuthService.PharmacistRole);
            User pharmacist = _service.Login("ivanova", "pharm123", out _);
            _service.SetActive(_admin, pharmacist.UserId, false);

            User user = _service.Login("ivanova", "pharm123", out string message);

            Assert.That(user, Is.Null);
            Assert.That(message, Does.Contain("заблокирована"));
        }

        [Test]
        public void CreateUser_ByPharmacist_AccessDenied()
        {
            var pharmacist = new User { UserId = 2, RoleName = AuthService.PharmacistRole };

            string result = _service.CreateUser(pharmacist, "petrov", "123456", "Петров И. И.", AuthService.PharmacistRole);

            Assert.That(result, Does.Contain("Недостаточно прав"));
        }

        [Test]
        public void CreateUser_DuplicateLogin_ReturnsError()
        {
            string result = _service.CreateUser(_admin, "admin", "123456", "Другой администратор", AuthService.AdminRole);

            Assert.That(result, Does.Contain("уже существует"));
        }
    }
}
