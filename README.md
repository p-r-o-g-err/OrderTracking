# Order Tracking

Веб-приложение для создания заказов и отслеживания их статусов с обновлениями в реальном времени.

## Стек

- **Backend:** .NET 8, ASP.NET Core Web API, EF Core.
- **Frontend:** React, TypeScript, Vite, React Query, SignalR client.
- **Данные и события:** PostgreSQL, Apache Kafka, SignalR.
- **Трассировка:** OpenTelemetry с экспортом в Jaeger.
- **Запуск:** Docker Compose; Nginx раздаёт frontend и проксирует запросы к API.
- **Тесты:** xUnit, интеграционные тесты с PostgreSQL через Testcontainers.

## Быстрый запуск всего приложения

Нужен Docker Desktop с запущенным Docker Engine. Выполняйте команды из корня репозитория в PowerShell:

```powershell
if (-not (Test-Path .env)) { Copy-Item .env.example .env }
docker compose --profile api --profile frontend up --build -d
```

При первом запуске дождитесь готовности сервисов:

```powershell
docker compose ps
```

Откройте приложение:

- Frontend: <http://localhost:5173>
- Swagger API: <http://localhost:8080/swagger/index.html>
- Traces (Jaeger): <http://localhost:16686>

В окружении Development API автоматически применяет EF Core миграции и добавляет демонстрационные заказы, если таблица заказов пуста. OpenTelemetry записывает HTTP, PostgreSQL и Kafka spans в Jaeger; локальное хранилище Jaeger временное. Данные PostgreSQL и Kafka сохраняются в Docker volumes после остановки.

Остановить приложение:

```powershell
docker compose --profile api --profile frontend down
```

Команда `down` сохраняет данные. Не добавляйте `-v`, если не хотите удалить volumes с данными PostgreSQL и Kafka.

Посмотреть логи:

```powershell
docker compose logs -f
```

Настройки Docker Compose находятся в `.env.example`. Перед запуском создайте `.env` из этого файла; при необходимости измените параметры подключения и порты.

## Структура проекта

```text
backend/
  src/
    OrderTracking.Api/            HTTP API, SignalR hub, фоновые службы и запуск
    OrderTracking.Application/    прикладные сценарии, DTO и интерфейсы
    OrderTracking.Domain/         сущности, статусы и бизнес-правила
    OrderTracking.Infrastructure/ PostgreSQL, EF Core, репозитории и Kafka
  tests/
    OrderTracking.UnitTests/
    OrderTracking.IntegrationTests/
frontend/
  src/
    api/                           HTTP-запросы к API
    components/                    общие компоненты и компоненты заказов
    hooks/                         клиентские хуки, включая SignalR
    pages/                         страницы списка и деталей заказа
    providers/                     провайдеры приложения
    styles/                        SCSS-стили
    types/                         TypeScript-типы
sql-task/
  GetClientPayments.sql            решение задания 2
docker-compose.yaml                сервисы приложения и инфраструктуры
```

## Задание 2

`sql-task\GetClientPayments.sql` содержит табличную функцию, которая возвращает сумму платежей по дням за указанный интервал дат, включая дни без платежей. Скрипт написан для MSSQL Server

## API и уведомления

- `GET /api/orders` — список заказов.
- `GET /api/orders/{id}` — заказ с историей статусов.
- `POST /api/orders` — создать заказ; пример тела: `{"description":"First test order"}`.
- `PATCH /api/orders/{id}/status` — изменить статус; пример тела: `{"status":"Shipped"}`.
- `/hubs/order-status` — SignalR hub. `SubscribeToOrders()` подписывает на изменения всех заказов, `SubscribeToOrder(orderId)` — выбранного заказа. Событие: `OrderStatusChanged`.

Примеры HTTP-запросов находятся в `backend\src\OrderTracking.Api\OrderTracking.Api.http`.

## Тесты

Для интеграционных тестов нужен Docker Desktop: они запускают временный PostgreSQL-контейнер.

```powershell
dotnet test backend\OrderTracking.slnx
```

Только unit-тесты:

```powershell
dotnet test backend\tests\OrderTracking.UnitTests\OrderTracking.UnitTests.csproj
```
