using NUnit.Framework;
using PharmacyWarehouse.BusinessLogic.Models;
using PharmacyWarehouse.BusinessLogic.Services;

namespace PharmacyWarehouse.Tests
{
    [TestFixture]
    public class StockServiceTests
    {
        private TestDatabase _db;
        private StockService _service;
        private int _batchId;
        private int _productId;
        private const int UserId = 1; // администратор, созданный EnsureDefaultAdmin

        [SetUp]
        public void Setup()
        {
            // Временная БД (отдельный файл) и тестовые данные: товар, партия с остатком 10
            _db = new TestDatabase();
            new AuthService(_db.ConnectionString).EnsureDefaultAdmin();

            var product = new Product { Name = "Парацетамол 500 мг", DosageForm = "таблетки", Price = 45 };
            new ProductService(_db.ConnectionString).Add(product);
            _productId = product.ProductId;

            _service = new StockService(_db.ConnectionString);
            _service.AddBatch(_productId, "A-001", DateTime.Today.AddYears(2));
            _batchId = 1;
            _service.RegisterOperation(_batchId, "IN", 10, UserId);
        }

        [TearDown]
        public void TearDown() => _db.Dispose();

        [Test]
        public void RegisterOperation_ZeroQuantity_ReturnsError()
        {
            // Act
            string result = _service.RegisterOperation(_batchId, "IN", 0, UserId);

            // Assert
            Assert.That(result, Does.Contain("больше нуля"));
        }

        [Test]
        public void RegisterOperation_OutMoreThanStock_ReturnsInsufficientError()
        {
            // Arrange: в партии 1 остаток = 10, пробуем списать 20
            // Act
            string result = _service.RegisterOperation(_batchId, "OUT", 20, UserId);

            // Assert
            Assert.That(result, Does.Contain("Недостаточно"));
            Assert.That(_service.GetBatchQuantity(_batchId), Is.EqualTo(10), "остаток не должен измениться");
        }

        [Test]
        public void RegisterOperation_In_IncreasesQuantity()
        {
            string result = _service.RegisterOperation(_batchId, "IN", 5, UserId, "Поставка");

            Assert.That(result, Does.Contain("успешно"));
            Assert.That(_service.GetBatchQuantity(_batchId), Is.EqualTo(15));
        }

        [Test]
        public void RegisterOperation_SeveralOperations_CorrectBalance()
        {
            // 10 + 5 - 3 - 2 = 10
            _service.RegisterOperation(_batchId, "IN", 5, UserId);
            _service.RegisterOperation(_batchId, "OUT", 3, UserId);
            _service.RegisterOperation(_batchId, "OUT", 2, UserId);

            Assert.That(_service.GetBatchQuantity(_batchId), Is.EqualTo(10));
            Assert.That(_service.GetOperations().Rows.Count, Is.EqualTo(4), "каждая операция записана в историю");
        }

        [Test]
        public void GetExpiringBatches_BatchExpiresIn10Days_IsReported()
        {
            // Arrange: вторая партия истекает через 10 дней, у первой срок — через 2 года
            _service.AddBatch(_productId, "S-EXP", DateTime.Today.AddDays(10));
            _service.RegisterOperation(2, "IN", 3, UserId);

            // Act
            List<string> expiring = _service.GetExpiringBatches(30);

            // Assert
            Assert.That(expiring, Has.Count.EqualTo(1));
            Assert.That(expiring[0], Does.Contain("S-EXP"));
        }

        [Test]
        public void AddBatch_DuplicateNumber_ReturnsError()
        {
            string result = _service.AddBatch(_productId, "A-001", DateTime.Today.AddYears(1));

            Assert.That(result, Does.Contain("уже существует"));
        }
    }
}
