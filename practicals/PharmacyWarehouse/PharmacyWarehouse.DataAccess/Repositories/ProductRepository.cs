using System.Data;

namespace PharmacyWarehouse.DataAccess.Repositories
{
    /// <summary>Доступ к таблице Products (CRUD).</summary>
    public class ProductRepository
    {
        private readonly string _connectionString;

        public ProductRepository(string connectionString) => _connectionString = connectionString;

        /// <summary>Список товаров; search — поиск по наименованию или действующему веществу.</summary>
        public DataTable GetAll(string search = null) => Db.Query(_connectionString, @"
            SELECT ProductId, Name, ActiveIngredient, Manufacturer, DosageForm, Price, RequiresPrescription
            FROM Products
            WHERE @search IS NULL OR Name LIKE '%' || @search || '%' OR ActiveIngredient LIKE '%' || @search || '%'
            ORDER BY Name", ("@search", string.IsNullOrWhiteSpace(search) ? null : search.Trim()));

        public int Add(string name, string activeIngredient, string manufacturer, string dosageForm,
                       double price, bool requiresPrescription) =>
            Convert.ToInt32(Db.Scalar(_connectionString, @"
                INSERT INTO Products (Name, ActiveIngredient, Manufacturer, DosageForm, Price, RequiresPrescription)
                VALUES (@name, @ingredient, @manufacturer, @form, @price, @rx);
                SELECT last_insert_rowid();",
                ("@name", name), ("@ingredient", activeIngredient), ("@manufacturer", manufacturer),
                ("@form", dosageForm), ("@price", price), ("@rx", requiresPrescription ? 1 : 0)));

        public void Update(int productId, string name, string activeIngredient, string manufacturer, string dosageForm,
                           double price, bool requiresPrescription) =>
            Db.Execute(_connectionString, @"
                UPDATE Products SET Name = @name, ActiveIngredient = @ingredient, Manufacturer = @manufacturer,
                       DosageForm = @form, Price = @price, RequiresPrescription = @rx
                WHERE ProductId = @id",
                ("@name", name), ("@ingredient", activeIngredient), ("@manufacturer", manufacturer),
                ("@form", dosageForm), ("@price", price), ("@rx", requiresPrescription ? 1 : 0), ("@id", productId));

        public void Delete(int productId) =>
            Db.Execute(_connectionString, "DELETE FROM Products WHERE ProductId = @id", ("@id", productId));

        /// <summary>Есть ли у товара партии (такой товар удалять нельзя — нарушится ссылочная целостность).</summary>
        public bool HasBatches(int productId) =>
            Convert.ToInt32(Db.Scalar(_connectionString, "SELECT COUNT(*) FROM Batches WHERE ProductId = @id",
                ("@id", productId))) > 0;
    }
}
