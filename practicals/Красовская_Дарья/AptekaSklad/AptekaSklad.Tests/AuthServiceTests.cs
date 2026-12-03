using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.BusinessLogic.Services;
using Xunit;

namespace AptekaSklad.Tests;

public class AuthServiceTests : TempDatabase
{
    private readonly AuthService _auth;

    public AuthServiceTests() => _auth = new AuthService(ConnectionString);

    [Fact]
    public void CreateHash_SamePassword_DifferentHashesBecauseOfSalt()
    {
        var first = PasswordHasher.CreateHash("qwerty1");
        var second = PasswordHasher.CreateHash("qwerty1");

        Assert.NotEqual(first.Hash, second.Hash);
        Assert.True(PasswordHasher.Verify("qwerty1", second.Hash, second.Salt));
    }

    [Fact]
    public void SignIn_CorrectAdmin_ReturnsAdminRole()
    {
        var result = _auth.SignIn("ADMIN", "Admin#2026", out User user); // логин без учёта регистра

        Assert.True(result.Success);
        Assert.True(user.IsAdmin);
    }

    [Fact]
    public void SignIn_DisabledUser_Rejected()
    {
        var pharmacist = new User { Login = "smirnova", FullName = "Смирнова О. В.", RoleName = User.PharmacistRole, IsActive = false };
        _auth.Register(Admin, pharmacist, "pharm2026");

        var result = _auth.SignIn("smirnova", "pharm2026", out User user);

        Assert.False(result.Success);
        Assert.Null(user);
    }

    [Fact]
    public void Register_ByPharmacist_Forbidden()
    {
        var pharmacist = new User { UserId = 99, RoleName = User.PharmacistRole };

        var result = _auth.Register(pharmacist, new User { Login = "x", FullName = "X", RoleName = User.PharmacistRole }, "123456");

        Assert.False(result.Success);
        Assert.Contains("только администратору", result.Message);
    }

    [Fact]
    public void Register_TakenLogin_Rejected()
    {
        var result = _auth.Register(Admin, new User { Login = "admin", FullName = "Дубль", RoleName = User.AdminRole }, "123456");

        Assert.False(result.Success);
        Assert.Contains("уже занят", result.Message);
    }
}
