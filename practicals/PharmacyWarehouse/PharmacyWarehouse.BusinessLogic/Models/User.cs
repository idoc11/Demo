namespace PharmacyWarehouse.BusinessLogic.Models
{
    public class User
    {
        public int UserId { get; set; }
        public string Login { get; set; }
        public string FullName { get; set; }
        public string RoleName { get; set; } // "Admin" или "Pharmacist"
        public bool IsActive { get; set; }
    }
}
