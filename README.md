# Modern Programming Labs

- **ПІБ:** Клімач Олександр Павлович
- **Група:** 301-пТК
- **Варіант:** 1 — Інтернет-магазин (OnlineStore)
- **.NET:** 10

Інтернет-магазин електроніки «TechNest»: покупець (`Customer`) формує замовлення (`Order`) з товарів (`Product`), оплачує його карткою або банківським переказом, після чого замовлення відправляється та доставляється. Неоплачене замовлення можна скасувати.

## Лабораторні

| № | Тема | Гілка |
|---|---|---|
| 1 | Git, структура рішення | `lab/01-git` |
| 2 | ООП, доменна модель | `lab/02-oop` |
| 3 | Records, nullable, pattern matching | `lab/03-modern-csharp` |
| 4 | Generics, колекції, LINQ | `lab/04-linq` |
| 5 | Delegates, events, extension methods | `lab/05-delegates-events` |
| 6 | Валідація та винятки | `lab/06-validation-exceptions` |
| 7 | JSON, файли, конфігурація | `lab/07-json-files-config` |
| 8 | Async, HTTP | `lab/08-async-http` |
| 9 | Модульні тести | `lab/09-unit-tests` |
| 10 | SOLID, DI, logging | `lab/10-solid-di-logging` |
| 11 | ASP.NET Core Minimal API | `lab/11-aspnet-api` |
| 12 | EF Core, SQLite | `lab/12-ef-core` |
| 13–15 | Командний мініпроєкт | окремий репозиторій [360-assessment-miniproject](https://github.com/klimach/360-assessment-miniproject) |

## Структура

```
src/
  OnlineStore.Domain/          сутності, value objects, правила
  OnlineStore.Application/     сервіси замовлень, статистика, абстракції (IPaymentMethod, IRepository<T>, INotificationService)
  OnlineStore.Infrastructure/  оплата, репозиторії, EF Core + міграції, підписники подій, сповіщення, JSON-звіт, HTTP-клієнт, тестові дані, реєстрація DI
  OnlineStore.App/             консольний застосунок (Generic Host)
  OnlineStore.Api/             ASP.NET Core Minimal API
tests/
  OnlineStore.Domain.Tests/
  OnlineStore.Application.Tests/
  OnlineStore.Infrastructure.Tests/
```

## Запуск

```bash
dotnet run --project src/OnlineStore.App
dotnet run --project src/OnlineStore.Api   # http://localhost:5276, створює onlinestore.db
dotnet test
```

## Доменна модель

| Тип | Вид | Стан | Поведінка |
|---|---|---|---|
| `Entity` | abstract class | `Id` | рівність за `Id` |
| `Product` | class | `Name`, `Price` | `ChangePrice()` |
| `Customer` | class | `Name`, `Email` (`required init`), `Address?`, `PhoneNumber?` | — |
| `Order` | class | `Customer`, `Status`, `Items`, `TotalAmount`, `Payment?` | `AddItem()`, `RemoveItem()`, `ChangeItemQuantity()`, `Pay()`, `Ship()`, `Deliver()`, `Cancel()` |
| `OrderItem` | class | `Product`, `Quantity`, `UnitPrice`, `Total` | змінюється лише через `Order` |
| `Address` | record | `City`, `Street`, `Building`, `PostalCode` | — |
| `PaymentReceipt` | record | `TransactionId`, `PaymentMethod`, `Amount` | — |

- `Order` зберігає позиції в `private List<OrderItem>`, назовні — `IReadOnlyCollection<OrderItem>`; ціна фіксується в момент додавання.
- `IPaymentMethod` → `CardPayment` (перевірка Луна), `BankTransferPayment` (IBAN mod-97).
- `Order.GetStatusDescription()`, `GetOrderCategory()` (`Small` / `Medium` / `Large`), `HasFreeDelivery` — switch expressions та property/relational patterns.

```
Created ──Pay()──▶ Paid ──Ship()──▶ Shipped ──Deliver()──▶ Delivered
   └──Cancel()──▶ Cancelled
```

Правила:

- ціна товару > 0, кількість > 0, назва та email не порожні, поштовий індекс — 5 цифр, телефон — `+` і 10–15 цифр;
- змінювати можна лише замовлення в статусі `Created`;
- порожнє, оплачене або скасоване замовлення не можна оплатити; сума оплати дорівнює сумі замовлення;
- відправити можна лише оплачене замовлення з адресою покупця, доставити — лише відправлене;
- скасувати можна лише замовлення в статусі `Created`.

Винятки:

| Ситуація | Виняток |
|---|---|
| порожні значення, некоректний формат, відсутній товар у замовленні | `ArgumentException` |
| ціна, кількість, сума ≤ 0 | `ArgumentOutOfRangeException` |
| операція недоступна в поточному статусі | `InvalidOperationException` |
| сума оплати ≠ сумі замовлення, відправка без адреси | `DomainRuleViolationException` (`InvalidOperationException` з назвою порушеного правила в `Rule`) |

Аргументи перевіряються до перевірки стану; після невдалої операції стан замовлення не змінюється, а `OrderPaid` не виникає. Консольний застосунок показує ці сценарії та зчитує кількість товару через `int.TryParse`.

## Репозиторій і статистика

`IRepository<T>` / `InMemoryRepository<T>` (`where T : Entity`): `Add`, `Remove`, `GetById`, `GetAll`. `SampleData.Seed()` створює 6 покупців, 10 товарів і 20 замовлень у всіх статусах.

`OrderStatisticsService` (продажі рахуються лише за оплаченими замовленнями):

| Метод | LINQ |
|---|---|
| `GetOrdersWithTotalAbove(1000)` | `Where` |
| `GetMostExpensiveOrders(5)` | `OrderByDescending`, `Take` |
| `GetTotalSales()` | `Sum` |
| `GetAverageOrderValue()` | `DefaultIfEmpty`, `Average` |
| `GetOrderCountByCustomer()` | `GroupBy`, `Count` |
| `GetOrderedProducts()` | `SelectMany`, `Distinct` |
| `GetBestSellingProducts(3)` | `SelectMany`, `GroupBy`, `Sum` |
| `GetCustomersWithSpendingAbove(5000)` | `GroupBy`, `Sum`, `Where` |
| `HasOrderWithTotalAbove(10000)` | `Any` |
| `GetSpendingByCustomerId()` | `ToDictionary` |

## Делегати, події, extension methods

- `OrderService(Action<string> log)` — `AddItem`, `Pay`, `Ship`, `Cancel` пишуть у logger; подія `OrderPaid` (`EventHandler<OrderPaidEventArgs>`) виникає лише після успішної оплати.
- Підписники `OrderPaid`: `NotificationService`, `LoggingService`.
- `DiscountPolicies`: `NoDiscount`, `TenPercentDiscount`, `TwentyPercentDiscount` — `Func<decimal, decimal>`.
- `OrderPredicates.IsLarge` — `Predicate<Order>` (`TotalAmount >= 5000`).
- `OrderExtensions`: `IsLargeOrder()`, `GetSummary()` та `GetTotalWithDiscount(policy)` у C# 14 `extension` block.

## JSON-звіт і конфігурація

`OrderReport(OrderId, CustomerName, Total, Status, ItemsCount)` — record для експорту, будується з `Order` через `OrderReport.From()`; доменні сутності не змінюються.

`JsonOrderReportStore` (`System.Text.Json`) зберігає список звітів у файл і зчитує його назад. Шлях і форматування беруться з `appsettings.json` (шлях відносно каталогу зібраного застосунку):

```json
{
  "Storage": {
    "FilePath": "data/orders-report.json",
    "WriteIndented": true
  }
}
```

Після зчитування консоль виводить записи, кількість замовлень і загальну суму. Відсутній файл (`FileNotFoundException`) та некоректний JSON (`JsonException`) обробляються з повідомленням без завершення програми.

## Зовнішні контакти (HTTP)

`ExternalContactsClient.GetUserAsync(int id, CancellationToken token)` отримує `ExternalUser(Id, Name, Email)` з [JSONPlaceholder](https://jsonplaceholder.typicode.com/) через один `HttpClient`; 404 → `null`. Адреса та тайм-аут — у `appsettings.json`:

```json
"ExternalApi": {
  "BaseUrl": "https://jsonplaceholder.typicode.com/",
  "TimeoutSeconds": 10
}
```

Консоль завантажує контакти 1–3 через `Task.WhenAll`, виводить їх у розділі «Контакти покупців» і порівнює час послідовних та одночасних запитів (`Stopwatch`). Обробляються неіснуючий користувач, недоступний сервер (`HttpRequestException`) і тайм-аут (`OperationCanceledException`).

`ExternalUser` — DTO зовнішнього довідника з тестовими даними; на відміну від `Customer`, він не має адреси, замовлень і доменних правил, тому замовлення з нього не створюються.

## DI та логування

`OrderApplicationService.PayOrderAsync(orderId, paymentMethod)` знаходить замовлення, оплачує його через `OrderService` (правила лишаються в `Order`), надсилає сповіщення через `INotificationService` і пише в `ILogger<OrderApplicationService>`: `Information` перед оплатою та після неї, `Warning` — якщо оплату відхилено (наприклад, скасоване замовлення); виняток передається далі.

| Інтерфейс | Реалізації |
|---|---|
| `INotificationService` | `ConsoleNotificationService`, `InMemoryNotificationService` |

Composition root — `DependencyInjection.AddOnlineStore()` в `OnlineStore.Infrastructure`, спільний для консолі (Generic Host) та API: репозиторії, `OrderService`, `OrderStatisticsService` — singleton, `OrderApplicationService` — transient. Реалізація сповіщень обирається в `appsettings.json` без змін сервісу:

```json
"Notifications": { "Channel": "Console" }
```

```bash
dotnet run --project src/OnlineStore.App -- --Notifications:Channel=InMemory
```

- SRP: `Order` — правила, `OrderService` — доменні операції й подія, `OrderApplicationService` — сценарій оплати, `*NotificationService` — доставка повідомлень.
- DIP: `OrderApplicationService` залежить від `IOrderRepository`, `INotificationService`, `ILogger<T>`, а не від конкретних класів.

## REST API

`OnlineStore.Api` — Minimal API поверх `OrderApplicationService`; замовлення зберігаються в SQLite (див. нижче), покупці й товари — довідник у пам'яті з `SampleData`.

| Маршрут | Відповіді |
|---|---|
| `GET /orders?status=Paid` | 200; 400 — невідомий статус |
| `GET /orders/{id}` | 200; 404 |
| `POST /orders` — `CreateOrderRequest(customerId, items[])` | 201 + `Location`; 400 — невідомий покупець чи товар, кількість ≤ 0, порожнє замовлення |
| `POST /orders/{id}/pay` — `PayOrderRequest(cardNumber \| iban)` | 200; 400 — некоректна картка / IBAN; 404; 409 — повторна оплата або скасоване замовлення |
| `GET /customers`, `GET /products` | 200 — довідники для створення замовлень |

Відповіді — DTO (`OrderResponse`, `PaymentResponse`), а не доменні сутності. `DomainExceptionHandler` перетворює винятки на ProblemDetails: `ArgumentException` → 400, `KeyNotFoundException` → 404, `InvalidOperationException` → 409. OpenAPI — `/openapi/v1.json` (Development), запити — `src/OnlineStore.Api/OnlineStore.Api.http`.

## База даних (EF Core + SQLite)

`OnlineStoreDbContext`: `OrderRow` 1 → N `OrderLineRow` (FK `OrderRowId`, каскадне видалення).

| Таблиця | Стовпці |
|---|---|
| `Orders` | `Id`, `CustomerId`, `CustomerName`, `Status`, `PaymentTransactionId`, `PaymentMethod`, `PaidAmount` |
| `OrderLines` | `Id`, `OrderRowId`, `ProductId`, `ProductName`, `Quantity`, `UnitPrice` (ціна на момент замовлення) |

`EfOrderRepository` реалізує `IOrderRepository` (`ToListAsync`, `FirstOrDefaultAsync`, `Include`, `AsNoTracking`, `SaveChangesAsync`) і перетворює рядки на `Order` через `Order.Restore()`, тож доменні сутності не мають публічних setters. Усі маршрути `/orders` працюють через SQLite; дані зберігаються після перезапуску API. Покупці й товари мають фіксовані `Id`, щоб збережені замовлення посилалися на них після перезапуску.

Рядок підключення — `ConnectionStrings:Default` в `src/OnlineStore.Api/appsettings.json` (`Data Source=onlinestore.db`). Під час старту API застосовує міграції й один раз записує 20 тестових замовлень. Файли `*.db` не потрапляють у Git, міграції лежать у `src/OnlineStore.Infrastructure/Persistence/Migrations`.

```bash
dotnet tool restore
dotnet ef migrations add <Name> --project src/OnlineStore.Infrastructure --startup-project src/OnlineStore.Api --output-dir Persistence/Migrations
dotnet ef database update --project src/OnlineStore.Infrastructure --startup-project src/OnlineStore.Api
```

## Тести

xUnit, `dotnet test` (138 тестів, без мережі та файлів попередніх запусків):

| Проєкт | Що перевіряє |
|---|---|
| `OnlineStore.Domain.Tests` | правила `Order`, `Product`, `Customer`, value objects, типи винятків і незмінність стану після помилки |
| `OnlineStore.Application.Tests` | LINQ-статистика, `OrderService` і `OrderPaid`, `OrderApplicationService`, extension methods, сценарії оформлення замовлення (`OrderCheckoutTests`) з fake `IPaymentMethod` |
| `OnlineStore.Infrastructure.Tests` | in-memory та EF Core репозиторії (SQLite in-memory), JSON-звіт, HTTP-клієнт з fake `HttpMessageHandler` |
