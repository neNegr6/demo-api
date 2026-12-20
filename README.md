# Сервис задач (Task Service API)

Сервис задач: REST API на ASP.NET Core 10 для проектов и задач внутри них. Задача проходит статусы `Todo`, `InProgress`, `Done`. Данные хранятся в PostgreSQL.

## Эндпоинты

| Метод и адрес | Что делает |
|---|---|
| `GET /api/projects` | Список проектов |
| `GET /api/projects/{id}` | Проект по номеру |
| `GET /api/projects/{id}/stats` | Статистика по задачам проекта |
| `POST /api/projects` | Создать проект |
| `PUT /api/projects/{id}` | Переименовать проект |
| `DELETE /api/projects/{id}` | Удалить проект вместе с задачами |
| `GET /api/tasks` | Список задач |
| `GET /api/tasks/{id}` | Задача по номеру |
| `POST /api/tasks` | Создать задачу |
| `PUT /api/tasks/{id}` | Изменить задачу |
| `PATCH /api/tasks/{id}/status` | Сменить статус задачи |
| `DELETE /api/tasks/{id}` | Удалить задачу |
| `GET /health/live` | Процесс работает |
| `GET /health/ready` | Сервис готов к запросам, база доступна |
| `GET /metrics` | Метрики Prometheus |

## Запуск

Нужен Docker Desktop. Команды для PowerShell, из корня репозитория:

```powershell
Copy-Item .env.example .env
docker compose up -d --build --wait
```

Проверьте, что всё поднялось:

```powershell
docker compose ps
curl.exe http://localhost:8080/health/ready
```

В первой команде у `api` и `db` должно быть состояние `healthy`, у `adminer` только `Up`. Вторая должна ответить `Healthy`. Если ответ `Unhealthy`, сервис работает, но база недоступна: посмотрите `docker compose logs db`.

Адреса:

- API: <http://localhost:8080/api/projects>
- Adminer, просмотр базы: <http://localhost:8083>, сервер `db`, база и пользователь `demo`, пароль из `.env`

При первом запуске в базу загружаются учебные данные из `db/seed.sql`.

Если порт 5432 занят, добавьте в `.env` строку `DB_PORT=15432`.

```powershell
docker compose down      # остановить, данные останутся
docker compose down -v   # остановить и удалить данные
```

## Разработка

Нужны Visual Studio 2026 и .NET 10 SDK. База работает в контейнере, сервис запускается из Visual Studio:

```powershell
docker compose up -d --wait db
docker compose stop api   # если был запущен весь стенд: освободить порт 8080
```

Откройте `DemoApi.slnx` и нажмите F5. Откроется Swagger: <http://localhost:8080/swagger>.

Строка подключения для разработки находится в `src/DemoApi/appsettings.Development.json`. Если вы меняли `DB_PORT` или `DB_PASSWORD`, поменяйте порт и пароль и там.

Устройство проекта описано в [STRUCTURE.md](STRUCTURE.md).

## Тесты

Интеграционным тестам нужна запущенная база:

```powershell
docker compose up -d --wait db
dotnet test
```

В Visual Studio: Обозреватель тестов, «Запустить все».
