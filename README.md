# DeliveryPlatform

Учебная микросервисная платформа доставки на C# и .NET 10. Синхронные проверки выполняются через REST, события доставки передаются асинхронно через Kafka.

## Стек

- C# 14, .NET 10, ASP.NET Core Web API;
- Entity Framework Core, PostgreSQL, Npgsql;
- Apache Kafka, Confluent.Kafka;
- YARP Reverse Proxy;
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
    Delivery -->|REST| Courier
    Delivery -->|delivery-events| Kafka[(Kafka)]
    Kafka --> Notification
    Customer --> Postgres[(PostgreSQL)]
    Courier --> Postgres
    Delivery --> Postgres
    Notification --> Postgres
```

| Компонент | Порт | Назначение |
| --- | ---: | --- |
| API Gateway | 5100 | Единая точка входа |
| CustomerService | 5101 | Клиенты |
| CourierService | 5102 | Курьеры и их доступность |
| DeliveryService | 5103 | Заказы доставки и статусы |
| NotificationService | 5104 | Kafka consumer и уведомления |
| PostgreSQL | 5435 | Отдельная БД для каждого сервиса |
| Kafka | 9092 | Асинхронные события |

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

## Основной сценарий

1. Создать клиента через `POST /api/customers`.
2. Создать курьера через `POST /api/couriers`.
3. Создать доставку через `POST /api/deliveries`; DeliveryService проверит клиента по REST.
4. Назначить курьера через `POST /api/deliveries/{id}/assign`; сервис проверит доступность курьера и переведет его в `Busy`.
5. DeliveryService сохранит изменение и отправит отдельный DTO `DeliveryEvent` в topic `delivery-events`.
6. NotificationService получит событие, выполнит до трех попыток обработки и параллельно сформирует Email, Push и SMS через `Task.WhenAll`.
7. Уникальный индекс `EventId + Channel` защищает уведомления от повторной обработки события.

## Тесты

```bash
dotnet test
```

Тесты проверяют EF Core CRUD клиентов и обработку Kafka DTO с тремя каналами уведомлений и идемпотентностью.

## Production notes

Для production-версии нужны transactional outbox, retry topic и DLT, распределенная трассировка OpenTelemetry, метрики consumer lag, авторизация и Testcontainers для интеграционных тестов.
