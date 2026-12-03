namespace PharmacyWarehouse.BusinessLogic.Models
{
    public class Product
    {
        public int ProductId { get; set; }
        public string Name { get; set; }
        public string ActiveIngredient { get; set; }
        public string Manufacturer { get; set; }
        public string DosageForm { get; set; }
        public double Price { get; set; }
        public bool RequiresPrescription { get; set; }
    }
}
