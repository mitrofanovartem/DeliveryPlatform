# DeliveryPlatform

Учебная микросервисная платформа доставки на C# и .NET 10. Проект показывает не только happy path, но и типичные для распределённых систем задачи: конкурентное резервирование ресурса, transactional outbox, идемпотентность, optimistic concurrency, retry и dead-letter topic.

## Стек

- C# 14, .NET 10, ASP.NET Core Web API;
- Entity Framework Core, PostgreSQL, Npgsql;
- Apache Kafka, Confluent.Kafka;
- YARP Reverse Proxy и rate limiting;
- xUnit;
- Docker и Docker Compose.

## Архитектура

```mermaid
flowchart LR
    Client --> Gateway[API Gateway / YARP]
    Gateway --> Customer[CustomerService]
    Gateway --> Courier[CourierService]
    Gateway --> Delivery[DeliveryService]
    Gateway --> Notification[NotificationService]

    Delivery -->|REST| Customer
    Delivery -->|atomic reserve/release| Courier
    Delivery --> DeliveryDb[(Delivery DB + Outbox)]
    DeliveryDb --> Publisher[Outbox Publisher]
    Publisher -->|delivery-events| Kafka[(Kafka)]
    Kafka --> Consumer[Notification Consumer]
    Consumer --> Notification
    Consumer -->|failed record| DLT[delivery-events-dlt]

    Customer --> CustomerDb[(Customer DB)]
    Courier --> CourierDb[(Courier DB)]
    Notification --> NotificationDb[(Notification DB)]
```

Каждый сервис владеет своей базой данных. Общая сборка `DeliveryPlatform.Contracts` содержит только версионированный интеграционный контракт `DeliveryEventV1`, а не доменные модели сервисов.

| Компонент | Адрес | Назначение |
| --- | --- | --- |
| API Gateway | `localhost:5100` | Единственная внешняя точка входа |
| CustomerService | `customer-service:8080` | Клиенты |
| CourierService | `courier-service:8080` | Курьеры и атомарные резервации |
| DeliveryService | `delivery-service:8080` | Доставки, state machine и outbox |
| NotificationService | `notification-service:8080` | Kafka consumer и уведомления |
| PostgreSQL | `localhost:5435` | Отдельная БД для каждого сервиса |
| Kafka | `localhost:9092` | События и DLT |

Внутренние HTTP-сервисы доступны только в Docker network; наружу опубликован Gateway.

## Гарантии и важные решения

### Transactional outbox

DeliveryService сохраняет изменение доставки и `OutboxMessage` одним вызовом `SaveChangesAsync`. Фоновый publisher отправляет событие в Kafka и только затем отмечает запись обработанной. Сбой Kafka больше не приводит к потере уже зафиксированного изменения.

Outbox даёт at-least-once доставку: повторная публикация допустима, поэтому consumer обязан быть идемпотентным.

### Атомарное назначение курьера

CourierService резервирует курьера условным SQL update: состояние меняется только из `Available` в `Busy` и привязывается к конкретному `DeliveryId`. Два параллельных запроса не могут успешно занять одного курьера.

DeliveryService использует optimistic concurrency через поле `Version`. Если сохранение доставки после резервации не удалось, выполняется компенсационный `release`.

### State machine доставки

Допустимые переходы:

```text
Created  -> Assigned (только через /assign)
Created  -> Cancelled
Assigned -> InTransit | Cancelled
InTransit -> Delivered | Cancelled
Delivered, Cancelled -> terminal
```

Повтор одинаковой команды идемпотентен. При `Delivered` или `Cancelled` курьер освобождается с проверкой `DeliveryId`.

### Надёжный Kafka consumer

- ручной commit offset;
- три попытки с backoff;
- повреждённые и необрабатываемые записи публикуются в `delivery-events-dlt`;
- offset фиксируется только после успешной обработки или успешной записи в DLT;
- при недоступности DLT consumer возвращается к исходному offset;
- контракт проверяет `SchemaVersion`.

NotificationService сначала создаёт записи каналов с уникальным индексом `EventId + Channel`, затем отправляет только каналы без статуса `Sent`. Внешнему sender передаётся стабильный idempotency key.

`LoggingNotificationSender` — намеренная локальная заглушка provider-адаптера. Его можно заменить реализациями Email/SMS/Push без изменения handler.

## Запуск

```bash
docker compose up -d --build
```

Проверка:

```bash
curl http://localhost:5100/health
curl http://localhost:5100/api/customers
curl http://localhost:5100/api/couriers
curl http://localhost:5100/api/deliveries
curl http://localhost:5100/api/notifications
```

Если проект уже запускался до появления EF Core migrations, старый volume создан через `EnsureCreated`. Для чистого локального старта его нужно один раз удалить:

```bash
# Удаляет только локальные данные этого Compose-проекта.
docker compose down -v
docker compose up -d --build
```

Пароль локального PostgreSQL можно переопределить:

```bash
POSTGRES_PASSWORD=my-local-password docker compose up -d --build
```

## Основной сценарий

1. Создать клиента через `POST /api/customers`.
2. Создать курьера через `POST /api/couriers`.
3. Создать доставку через `POST /api/deliveries`, передав уникальный `requestId`.
4. Назначить курьера через `POST /api/deliveries/{id}/assign`.
5. Перевести доставку в `InTransit`, затем `Delivered`.
6. Проверить уведомления через `GET /api/notifications`.

Пример создания доставки:

```json
{
  "requestId": "11111111-1111-1111-1111-111111111111",
  "customerId": "22222222-2222-2222-2222-222222222222",
  "pickupAddress": "Москва, ул. Лесная, 1",
  "destinationAddress": "Москва, ул. Тверская, 10",
  "description": "Документы"
}
```

Повтор запроса с тем же `requestId` вернёт уже созданную доставку и не создаст второе событие.

## Health checks

У каждого сервиса есть:

- `/health/live` — процесс работает;
- `/health/ready` — сервис может подключиться к PostgreSQL;
- `/health` — совместимый alias readiness.

Compose ожидает готовности PostgreSQL и Kafka до запуска зависимых сервисов.

## Миграции

Все сервисы используют EF Core migrations:

```bash
dotnet tool restore
dotnet ef database update \
  --project src/Services/DeliveryService/DeliveryPlatform.DeliveryService.csproj
```

При старте учебного стенда миграции применяются автоматически. Для production это следует вынести в отдельный deployment job, чтобы несколько replicas не мигрировали одну базу одновременно.

## Тесты

```bash
dotnet test
```

Тесты проверяют:

- CRUD и нормализацию клиента;
- идемпотентное создание доставки и запись в outbox;
- happy path state machine и освобождение курьера;
- запрет недопустимого перехода;
- конфликт резервации курьера;
- идемпотентную обработку события по трём каналам.

## Осознанные ограничения

Проект остаётся учебным, поэтому следующие задачи не замаскированы «упрощённой production-реализацией»:

- authentication/authorization через внешний OIDC provider;
- реальные Email/SMS/Push adapters;
- OpenTelemetry traces, metrics и consumer lag dashboard;
- distributed lock/claim для нескольких replicas outbox publisher;
- retry topics с длительным backoff вместо короткого локального retry;
- Testcontainers end-to-end тесты PostgreSQL + Kafka;
- secrets manager и TLS для production-инфраструктуры.

Gateway уже ограничивает частоту запросов, а внутренние сервисы не публикуются наружу, но это не заменяет полноценную авторизацию.

Все collection endpoints поддерживают `page` и `pageSize`; максимальный размер страницы — 200 записей.
