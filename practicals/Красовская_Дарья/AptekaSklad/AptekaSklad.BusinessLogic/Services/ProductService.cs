using System.Data;
using AptekaSklad.BusinessLogic.Models;
using AptekaSklad.DataAccess.Repositories;

namespace AptekaSklad.BusinessLogic.Services;

public class ProductService
{
    private readonly ProductRepository _repository;

    public ProductService(string connectionString) => _repository = new ProductRepository(connectionString);

    public DataTable Search(string filter = null) => _repository.GetList(filter);

    public Product Get(int productId)
    {
        DataRow row = _repository.GetById(productId);
        if (row == null) return null;
        return new Product
        {
            ProductId = productId,
            Name = row["Name"].ToString(),
            ActiveIngredient = row["ActiveIngredient"].ToString(),
            Manufacturer = row["Manufacturer"].ToString(),
            DosageForm = row["DosageForm"].ToString(),
            Price = Convert.ToDouble(row["Price"]),
            RequiresPrescription = Convert.ToInt64(row["RequiresPrescription"]) == 1
        };
    }

    /// <summary>Проверка обязательных полей: список всех найденных ошибок.</summary>
    public List<string> Validate(Product product)
    {
        var errors = new List<string>();
        if (string.IsNullOrWhiteSpace(product.Name)) errors.Add("не указано наименование");
        else if (product.Name.Trim().Length > 200) errors.Add("наименование длиннее 200 символов");
        if (product.Price <= 0) errors.Add("цена должна быть больше 0");
        if (string.IsNullOrWhiteSpace(product.DosageForm)) errors.Add("не указана форма выпуска");
        return errors;
    }

    /// <summary>Добавление (ProductId = 0) или изменение существующего товара.</summary>
    public OperationResult Save(Product product)
    {
        var errors = Validate(product);
        if (errors.Count > 0)
            return OperationResult.Fail("Исправьте данные товара: " + string.Join("; ", errors) + ".");

        if (product.ProductId == 0)
        {
            product.ProductId = _repository.Insert(product.Name.Trim(), product.ActiveIngredient?.Trim(), product.Manufacturer?.Trim(),
                product.DosageForm.Trim(), product.Price, product.RequiresPrescription);
            return OperationResult.Ok("Товар добавлен в справочник.");
        }

        _repository.Update(product.ProductId, product.Name.Trim(), product.ActiveIngredient?.Trim(), product.Manufacturer?.Trim(),
            product.DosageForm.Trim(), product.Price, product.RequiresPrescription);
        return OperationResult.Ok("Карточка товара обновлена.");
    }

    public OperationResult Delete(int productId)
    {
        if (_repository.IsUsedInBatches(productId))
            return OperationResult.Fail("Товар нельзя удалить: по нему зарегистрированы партии и складские операции.");
        _repository.Remove(productId);
        return OperationResult.Ok("Товар удалён.");
    }
}
