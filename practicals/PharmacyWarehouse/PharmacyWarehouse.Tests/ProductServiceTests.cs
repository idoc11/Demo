using NUnit.Framework;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.Tests
{
    [TestFixture]
    public class ProductServiceTests
    {
        private TestDatabase _db;
        private ProductService _service;

        [SetUp]
        public void Setup()
        {
            _db = new TestDatabase();
            _service = new ProductService(_db.ConnectionString);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        [Test]
        public void Add_EmptyName_ReturnsValidationError()
        {
            string result = _service.Add(new Product { Name = "  ", Price = 100 });

            Assert.That(result, Does.Contain("наименование"));
            Assert.That(_service.GetAll().Rows.Count, Is.EqualTo(0));
        }

        [Test]
        public void Add_ZeroPrice_ReturnsValidationError()
        {
            string result = _service.Add(new Product { Name = "Аспирин", Price = 0 });

            Assert.That(result, Does.Contain("больше нуля"));
        }

        [Test]
        public void Add_ValidProduct_SavedAndFoundBySearch()
        {
            _service.Add(new Product { Name = "Ибупрофен 200 мг", ActiveIngredient = "Ибупрофен", Price = 120 });

            Assert.That(_service.GetAll("Ибупроф").Rows.Count, Is.EqualTo(1));
            Assert.That(_service.GetAll("Аспирин").Rows.Count, Is.EqualTo(0));
        }

        [Test]
        public void Delete_ProductWithBatches_ReturnsError()
        {
            var product = new Product { Name = "Анальгин", Price = 60 };
            _service.Add(product);
            new StockService(_db.ConnectionString).AddBatch(product.ProductId, "B-1", DateTime.Today.AddYears(1));

            string result = _service.Delete(product.ProductId);

            Assert.That(result, Does.Contain("Нельзя удалить"));
            Assert.That(_service.GetAll().Rows.Count, Is.EqualTo(1));
        }
    }
}
