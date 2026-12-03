using System.Data;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.DataAccess.Repositories;

namespace PharmacyWarehouse.BusinessLogic.Services
{
    /// <summary>Бизнес-логика справочника товаров: проверка обязательных полей и CRUD.</summary>
    public class ProductService
    {
        private readonly ProductRepository _products;

        public ProductService(string connectionString) => _products = new ProductRepository(connectionString);

        public DataTable GetAll(string search = null) => _products.GetAll(search);

        /// <summary>Возвращает текст ошибки или null, если данные корректны.</summary>
        public string Validate(Product product)
        {
            if (product == null) return "Данные товара не заполнены.";
            if (string.IsNullOrWhiteSpace(product.Name)) return "Укажите наименование товара.";
            if (product.Price <= 0) return "Цена должна быть больше нуля.";
            return null;
        }

        public string Add(Product product)
        {
            string error = Validate(product);
            if (error != null) return error;
            product.ProductId = _products.Add(product.Name.Trim(), product.ActiveIngredient, product.Manufacturer,
                product.DosageForm, product.Price, product.RequiresPrescription);
            return "Товар успешно добавлен.";
        }

        public string Update(Product product)
        {
            string error = Validate(product);
            if (error != null) return error;
            if (product.ProductId <= 0) return "Выберите товар для редактирования.";
            _products.Update(product.ProductId, product.Name.Trim(), product.ActiveIngredient, product.Manufacturer,
                product.DosageForm, product.Price, product.RequiresPrescription);
            return "Товар успешно обновлён.";
        }

        public string Delete(int productId)
        {
            if (productId <= 0) return "Выберите товар для удаления.";
            if (_products.HasBatches(productId))
                return "Нельзя удалить товар: по нему есть партии на складе.";
            _products.Delete(productId);
            return "Товар успешно удалён.";
        }
    }
}
