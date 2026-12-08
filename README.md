# Order Tracking

Веб-приложение для создания заказов и отслеживания их статусов. Сейчас реализован backend на .NET 8, ASP.NET Core, EF Core, PostgreSQL, Kafka и SignalR.

## Запуск backend через Docker Compose

Требуются Docker Desktop и .NET SDK 8 (для применения EF Core миграций).

Из корня репозитория в PowerShell:

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose up -d postgres kafka
```

Дождитесь состояния `healthy` у PostgreSQL и Kafka (`docker compose ps`). Затем примените миграции:

```powershell
Set-Location backend
dotnet tool restore
dotnet tool run dotnet-ef -- database update --project src\OrderTracking.Infrastructure\OrderTracking.Infrastructure.csproj --startup-project src\OrderTracking.Api\OrderTracking.Api.csproj
Set-Location ..
```

Настройки по умолчанию в `.env.example` должны совпадать с локальной строкой подключения в `backend\src\OrderTracking.Api\appsettings.Development.json`. Если меняете имя базы, пользователя или пароль, обновите и строку подключения.

Запустите API:

```powershell
docker compose --profile api up --build -d
```

Compose создаст Kafka topic до запуска API. Swagger UI будет доступен по адресу <http://localhost:8080/swagger/index.html>. Логи сервисов:

```powershell
docker compose logs -f backend
```

Остановка:

```powershell
docker compose --profile api down
```

Данные PostgreSQL и Kafka хранятся в Docker volumes и сохраняются после остановки.

## API и уведомления

- `GET /api/orders` — список заказов.
- `GET /api/orders/{id}` — заказ по идентификатору.
- `POST /api/orders` — создание заказа; тело, например: `{"description":"First test order"}`.
- `PATCH /api/orders/{id}/status` — смена статуса; тело, например: `{"status":"Shipped"}`.
- `/hubs/order-status` — SignalR hub. Вызовите `SubscribeToOrder(orderId)`, чтобы получать событие `OrderStatusChanged` по этому заказу.

Дополнительные примеры HTTP-запросов находятся в `backend\src\OrderTracking.Api\OrderTracking.Api.http`.

## Тесты

Интеграционные тесты запускают временный PostgreSQL-контейнер, поэтому для них нужен Docker Desktop.

```powershell
dotnet restore backend\OrderTracking.slnx --source https://api.nuget.org/v3/index.json
dotnet test backend\OrderTracking.slnx --no-restore
```

Только unit-тесты:

```powershell
dotnet test backend\tests\OrderTracking.UnitTests\OrderTracking.UnitTests.csproj --no-restore
```
