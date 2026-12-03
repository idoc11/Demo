# ИС учёта товара на складе аптеки (C# / WinForms / SQLite)

Структура решения — по разделу 4 методички:

```
PharmacyWarehouse.sln
├── PharmacyWarehouse.UI             WinForms: Forms/ (LoginForm, MainForm, ProductForm, OperationForm, ReportForm, UserForm), Program.cs, Session.cs
├── PharmacyWarehouse.BusinessLogic  Services/ (AuthService, PasswordHasher, ProductService, StockService, ReportService), Models/
├── PharmacyWarehouse.DataAccess     Repositories/ (UserRepository, ProductRepository, StockRepository), DatabaseInitializer.cs
└── PharmacyWarehouse.Tests          NUnit: StockServiceTests, ProductServiceTests, AuthServiceTests (15 тестов)
```

## Запуск
1. Открыть `PharmacyWarehouse.sln` в Visual Studio 2022 (Windows, .NET 8 SDK).
2. NuGet-пакеты восстановятся сами: `System.Data.SQLite.Core`, `ClosedXML`, `NUnit`, `NUnit3TestAdapter`, `Microsoft.NET.Test.Sdk`.
3. Сделать `PharmacyWarehouse.UI` запускаемым проектом и нажать F5. База `pharmacy.db` создаётся рядом с exe при первом запуске.
4. Первый вход: **admin / admin123**. После входа создайте фармацевта в разделе «Пользователи».
5. Тесты: «Тест → Обозреватель тестов → Запустить все».

## Соответствие чек-листу (раздел 8)
| № | Компонент | Где реализовано |
|---|---|---|
| 1 | База данных: 5 таблиц с внешними ключами | `DatabaseInitializer.cs` (схема из п. 3.1), `Foreign Keys=True` |
| 2 | Авторизация: хеш SHA-256 с солью | `LoginForm`, `AuthService.Login`, `PasswordHasher` |
| 3 | Роли | `MainForm_Load` скрывает `btnManageUsers`; `AuthService` дополнительно проверяет права |
| 4 | CRUD товаров | `ProductForm`, `ProductService` (поиск, валидация, запрет удаления товара с партиями) |
| 5 | Приход и расход с проверкой остатка | `OperationForm`, `StockService.RegisterOperation` (транзакция, история) |
| 6 | Отчёт и экспорт в .xlsx | `ReportForm`, `ReportService.ExportStockReport` (ClosedXML) |
| 7 | Уведомления | `MessageBox` с заголовком и пиктограммой; предупреждение о сроках годности (≤ 30 дней) при открытии главной формы |
| 8 | Юнит-тесты (не менее 5–7) | 15 тестов NUnit на временной БД |
| 9 | Пояснительная записка и руководство пользователя | `Пояснительная_записка_Кудрин.docx` (56 стр.): разделы по п. 7 методички, руководство пользователя — приложение А, листинги — приложение Б. Скриншоты форм вставить на места с пометкой «[Вставить скриншот…]», в таблице ручного тестирования заполнить графу «Результат» |
| 10 | Защита | демонстрация входа под admin и фармацевтом |

## Отличия от кода методички
- В схеме добавлено `IF NOT EXISTS`, чтобы база не пересоздавалась при каждом запуске.
- В тестах вместо `:memory:` используется временный файл. Каждый сервис открывает своё подключение, а база в памяти существует только внутри одного подключения.
- Справочник товаров редактирует только администратор: в п. 1.2 методички «настройка справочников» отнесена к его правам. Фармацевт видит список товаров, оформляет приход и расход, смотрит отчёты.
