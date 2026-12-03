using PharmacyWarehouse.BusinessLogic.Models;

namespace PharmacyWarehouse.UI
{
    /// <summary>Текущий пользователь после входа (раздел 5.5 методички).</summary>
    public static class Session
    {
        public static int UserId { get; set; }
        public static string UserName { get; set; }
        public static string RoleName { get; set; } // "Admin" или "Pharmacist"

        public static bool IsAdmin => RoleName == "Admin";

        public static User CurrentUser => new User { UserId = UserId, FullName = UserName, RoleName = RoleName, IsActive = true };
    }
}
