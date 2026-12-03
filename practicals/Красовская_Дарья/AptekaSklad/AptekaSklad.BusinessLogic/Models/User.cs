namespace AptekaSklad.BusinessLogic.Models;

public class User
{
    public const string AdminRole = "Admin";
    public const string PharmacistRole = "Pharmacist";

    public int UserId { get; set; }
    public string Login { get; set; }
    public string FullName { get; set; }
    public string RoleName { get; set; }
    public bool IsActive { get; set; } = true;

    public bool IsAdmin => RoleName == AdminRole;

    public string RoleTitle => IsAdmin ? "Администратор" : "Фармацевт";
}
