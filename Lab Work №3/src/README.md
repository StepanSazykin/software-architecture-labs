# Запуск учебного API скоринга

Реализован UC-01 «Запросить скоринг из заявки». Для локального запуска нужны **.NET SDK 8** и **PostgreSQL** с утилитами `createdb` и `psql`. Пакет Npgsql восстанавливается командой `dotnet restore`. API принимает запросы на локальном адресе `127.0.0.1:5080` от учебного инициатора.

## 1. Создать демонстрационную базу

Откройте PowerShell в папке `Lab Work №3/src`. Выполните команды для отдельной пустой базы. Укажите пользователя своего экземпляра PostgreSQL, если он отличается от `postgres`.

```powershell
createdb -h 127.0.0.1 -U postgres scoring_lab3
psql -h 127.0.0.1 -U postgres -d scoring_lab3 -v ON_ERROR_STOP=1 -c "SET client_encoding TO 'UTF8';" -f .\db\schema.sql -f .\db\demo-data.sql
```

Схема и учебные данные предназначены для однократного применения к пустой базе. `demo-data.sql` выставляет пограничные даты относительно текущей даты UTC. Для повторной демонстрации с чистыми данными можно создать другую пустую базу и подставить её имя в команды.

## 2. Собрать и запустить API

```powershell
dotnet restore .\Scoring.Api\Scoring.Api.csproj
dotnet build .\Scoring.Api\Scoring.Api.csproj --no-restore
$env:SCORING_DB = 'Host=127.0.0.1;Port=5432;Database=scoring_lab3;Username=postgres;Password=ВАШ_ЛОКАЛЬНЫЙ_ПАРОЛЬ'
dotnet run --project .\Scoring.Api\Scoring.Api.csproj --no-build
```

Введите свой пароль к БД только в локальном терминале. Оставьте это окно открытым, пока выполняете запросы во втором PowerShell.

## 3. Проверить ответы

```powershell
$api = 'http://127.0.0.1:5080/api/requests'
curl.exe -i -X POST "$api/10/participants/1001/scorings"
curl.exe -i -X POST "$api/10/participants/1002/scorings"
curl.exe -i -X POST "$api/20/participants/2002/scorings"
curl.exe -i -X POST "$api/10/participants/1003/scorings"
curl.exe -i -X POST "$api/20/participants/1001/scorings"
```

| № | Сценарий | Ожидается при первом прогоне |
|---|---|---|
| 1 | Результат завершён ровно 90 дней назад | 200, `ReusedResult`, `scoringId` = 501 |
| 2 | По контрагенту пока нет проверок | 201, `Created` |
| 3 | Контрагент из второго запроса участвует в другой заявке | 200, `ReusedActive`, ID совпадает с ID из запроса 2 |
| 4 | Результат завершён 91 день назад | 201, `Created`, новый ID |
| 5 | Участник 1001 относится к заявке 10 | 404 для заявки 20 |

Повтор запроса 2 после создания карточки вернёт 200 и тот же ID. Остановить API можно через **Ctrl+C**.

- [.NET SDK для Windows](https://learn.microsoft.com/en-us/dotnet/core/install/windows)
- [Документация Npgsql](https://www.npgsql.org/doc/basic-usage.html)
