using AptekaSklad.BusinessLogic.Models;

namespace AptekaSklad.UI;

/// <summary>Сведения о вошедшем пользователе (раздел 5.5 методички).</summary>
public static class Session
{
    public static int UserId { get; set; }
    public static string UserName { get; set; }
    public static string RoleName { get; set; } // "Admin" или "Pharmacist"

    public static User User => new() { UserId = UserId, FullName = UserName, RoleName = RoleName };

    public static void Start(User user)
    {
        UserId = user.UserId;
        UserName = user.FullName;
        RoleName = user.RoleName;
    }
}
