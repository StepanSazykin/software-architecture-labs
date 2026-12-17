# Лабораторная работа № 3. Принципы проектирования на уровне методов и классов

## Титульный блок

| Поле | Значение |
|---|---|
| **Учащийся** | Сазыкин Степан Викторович |
| **Группа** | РИС-23-4 |
| **Вариант** | Индивидуальный вариант по теме ВКР «Анализ и переработка процесса скоринга контрагентов лизинговой компании на базе платформы GreenData» |
| **Ссылка на работу № 1** | [Требования к системе скоринга](https://github.com/StepanSazykin/software-architecture-labs/pull/1) |
| **Ссылка на работу № 2** | [Архитектура системы скоринга в нотации C4](https://github.com/StepanSazykin/software-architecture-labs/pull/2) |
| **Хранилище** | [software-architecture-labs](https://github.com/StepanSazykin/software-architecture-labs) |
| **Выбранный вариант использования** | UC-01 [FR-01] «Запросить скоринг из заявки». Внутри используются UC-03 [FR-03] и UC-04 [FR-04] |

**Тема** — использование принципов проектирования на уровне методов и классов.

**Цель** — реализовать сквозной сценарий с применением KISS, YAGNI, DRY и SOLID.

## Краткое описание выбранного варианта использования

Инициатор запрашивает скоринг участника заявки. API определяет контрагента по участнику и проверяет, есть ли действующий результат или уже начатая проверка. Если подходящей проверки нет, API создаёт карточку и назначает учебному инициатору задачу сбора документов. После выбора карточки API связывает её с участником и записывает действие в аудит. Сценарий выбран из-за ветвления по сроку действия и риска создать два скоринга при одновременных запросах.

## Оглавление

1. [Диаграмма контейнеров](#1-диаграмма-контейнеров)
2. [Диаграмма компонентов](#2-диаграмма-компонентов)
3. [Диаграмма последовательности](#3-диаграмма-последовательности)
4. [Модель базы данных](#4-модель-базы-данных)
5. [Применение основных принципов разработки](#5-применение-основных-принципов-разработки)
6. [Дополнительные принципы разработки](#6-дополнительные-принципы-разработки)
7. [Запуск и проверка](#7-запуск-и-проверка)

## 1. Диаграмма контейнеров

На диаграмме C4 уровня L2 из ЛР № 2 оранжевой рамкой выделены **API скоринга** и его хранилище **PostgreSQL**. Команда UC-01 проходит синхронно через этот API и завершается после записи в БД. Обработчик событий из ЛР № 2 нужен при доставке обновлений в GreenData. В этой работе реализован запуск проверки из заявки.

![Контейнеры системы скоринга с выделенным API](./Lab%20Work%20%E2%84%963/docs/c4/02-containers.png)

## 2. Диаграмма компонентов

На диаграмме C4 уровня L3 выделены четыре компонента API, реализованные в работе. PostgreSQL показан за границей контейнера API как отдельное хранилище. Для локального запуска команда из GreenData воспроизводится HTTP-запросом от учебного инициатора. Передача пользовательского контекста и проверка ролей относятся к интеграции с GreenData из ЛР № 2.

![Компоненты API в сценарии UC-01](./Lab%20Work%20%E2%84%963/docs/c4/03-components-api.png)

[Редактируемый исходник двух диаграмм C4](./Lab%20Work%20%E2%84%963/src/diagrams/scoring-lab3-c4.drawio)

| № | Компонент | Роль | Функциональное требование | Файл с кодом |
|---|---|---|---|---|
| [1] | Контроллер скоринга | Принимает HTTP-команду, проверяет ID и формирует ответ | FR-01 | [ScoringEndpoint.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/ScoringEndpoint.cs) |
| [2] | Сервис сценариев | Выбирает ветвь, связывает карточку с участником и инициирует запись аудита | FR-01, FR-03, FR-04 | [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs) |
| [3] | Правила скоринга | Проверяют действие завершённого результата на дату запроса | FR-03 | [CalendarDayValidityPolicy.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/CalendarDayValidityPolicy.cs) |
| [4] | Репозиторий скоринга | Выполняет чтение и запись в PostgreSQL в границах одной транзакции | FR-01, FR-03, FR-04, NFR-02 | [PostgresScoringStore.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/PostgresScoringStore.cs) |

## 3. Диаграмма последовательности

Диаграмма показывает UC-01 от HTTP-запроса до фиксации транзакции и ответа. При отсутствии участника в заявке API возвращает **404**. После блокировки строки контрагента сервис проверяет дату завершения последнего скоринга. При действующем результате или уже начатой проверке API возвращает **200** и ID переиспользованной карточки. Если сервис создаёт карточку, он возвращает **201** и её ID только после фиксации карточки, задачи сбора документов, связи и записи аудита.

[Отдельный исходник диаграммы последовательности](./Lab%20Work%20%E2%84%963/src/diagrams/scoring-sequence.mmd)

```mermaid
sequenceDiagram
actor I as Инициатор (через GreenData)
participant H as Контроллер скоринга
participant S as Сервис сценариев
participant P as Правила скоринга
participant R as Репозиторий скоринга
participant D as PostgreSQL
I->>H: POST /api/requests/{requestId}/participants/{participantId}/scorings
alt Идентификаторы неположительные
    H-->>I: 400 Bad Request
else Идентификаторы корректны
    H->>S: ExecuteAsync(requestId, participantId, ct)
    S->>R: InTransactionAsync(operation, ct)
    R->>D: BEGIN (READ COMMITTED)
    D-->>R: Транзакция
    S->>R: FindParticipantAsync(requestId, participantId, ct)
    R->>D: SELECT участника (requestId, participantId)
    D-->>R: Контрагент или пустой результат
    R-->>S: Participant или null
    alt Участник отсутствует в заявке
        S-->>R: operation возвращает null
        R->>D: COMMIT
        D-->>R: Подтверждение
        R-->>S: null
        S-->>H: null
        H-->>I: 404 Not Found
    else Участник найден
        S->>R: LockCounterpartyAsync(counterpartyId, ct)
        R->>D: SELECT id FOR NO KEY UPDATE (counterpartyId)
        D-->>R: Строка заблокирована
        R-->>S: Блокировка получена
        S->>R: FindLatestResultAsync(counterpartyId, today, ct)
        R->>D: SELECT последний завершённый скоринг (counterpartyId, today)
        D-->>R: Результат или пустой набор
        R-->>S: CompletedScoring или null
        opt Найден завершённый результат
            S->>P: IsCurrent(completedOn, today)
            P-->>S: true / false
        end
        alt Есть действующий результат
            Note over S: ReusedResult
        else Действующего результата нет
            S->>R: FindActiveAsync(counterpartyId, ct)
            R->>D: SELECT проверку InProgress (counterpartyId)
            D-->>R: ID или пустой результат
            R-->>S: scoringId или null
            alt Проверка уже идёт
                Note over S: ReusedActive
            else Проверок нет
                S->>R: CreateAsync(counterpartyId, now, ct)
                R->>D: INSERT карточку и задачу сбора документов (counterpartyId, now)
                D-->>R: scoringId
                R-->>S: scoringId, ветвь Created
            end
        end
        S->>R: LinkParticipantAsync(participantId, scoringId, now, ct)
        R->>D: INSERT ON CONFLICT DO NOTHING (participantId, scoringId, now)
        D-->>R: Число добавленных строк
        R-->>S: linked
        opt Связь добавлена
            S->>R: RecordAuditAsync(scoringId, participantId, outcome, now, ct)
            R->>D: INSERT scoring_audit (scoringId, participantId, outcome, now)
            D-->>R: Запись сохранена
            R-->>S: Завершение
        end
        S-->>R: operation возвращает ScoringResponse
        R->>D: COMMIT
        D-->>R: Подтверждение
        R-->>S: ScoringResponse
        S-->>H: ScoringResponse
        H-->>I: 201 Created или 200 OK, scoringId и outcome
    end
end
```

## 4. Модель базы данных

[Отдельный исходник ERD](./Lab%20Work%20%E2%84%963/src/diagrams/scoring-erd.mmd) · [Схема PostgreSQL](./Lab%20Work%20%E2%84%963/src/db/schema.sql)

```mermaid
erDiagram
    COUNTERPARTY ||--o{ REQUEST_PARTICIPANT : "участвует через"
    LEASE_REQUEST ||--o{ REQUEST_PARTICIPANT : "включает"
    COUNTERPARTY ||--o{ SCORING_CARD : "проходит"
    SCORING_CARD ||--o| SCORING_RESULT : "получает"
    SCORING_CARD ||--o| DOCUMENT_COLLECTION_TASK : "открывает"
    REQUEST_PARTICIPANT ||--o{ PARTICIPANT_SCORING : "связан через"
    SCORING_CARD ||--o{ PARTICIPANT_SCORING : "применяется через"
    PARTICIPANT_SCORING ||--|{ SCORING_AUDIT : "фиксируется в"
    COUNTERPARTY {
        bigint id PK "NOT NULL UNIQUE"
        text external_ref UK "NOT NULL UNIQUE"
        text legal_name "NOT NULL"
    }
    LEASE_REQUEST {
        bigint id PK "NOT NULL UNIQUE"
        text request_number UK "NOT NULL UNIQUE"
    }
    REQUEST_PARTICIPANT {
        bigint id PK "NOT NULL UNIQUE"
        bigint request_id FK "NOT NULL, часть U1"
        bigint counterparty_id FK "NOT NULL, часть U1"
        text role "NOT NULL, часть U1"
    }
    SCORING_CARD {
        bigint id PK "NOT NULL UNIQUE"
        bigint counterparty_id FK "NOT NULL, U2 при InProgress"
        text status "NOT NULL"
        timestamptz created_at "NOT NULL"
    }
    SCORING_RESULT {
        bigint scoring_id PK, FK "NOT NULL UNIQUE"
        date completed_on "NOT NULL"
        text decision "NOT NULL"
    }
    DOCUMENT_COLLECTION_TASK {
        bigint scoring_id PK, FK "NOT NULL UNIQUE"
        text assignee "NOT NULL"
        text status "NOT NULL"
        timestamptz created_at "NOT NULL"
    }
    PARTICIPANT_SCORING {
        bigint participant_id PK, FK "NOT NULL, часть составного PK"
        bigint scoring_id PK, FK "NOT NULL, часть составного PK"
        timestamptz linked_at "NOT NULL"
    }
    SCORING_AUDIT {
        bigint id PK "NOT NULL UNIQUE"
        bigint participant_id FK "NOT NULL, часть составного FK"
        bigint scoring_id FK "NOT NULL, часть составного FK"
        text action "NOT NULL"
        text actor "NOT NULL"
        timestamptz occurred_at "NOT NULL"
    }
```

В нотации Crow’s Foot `||` означает «ровно один», `o|` — «ноль или один», `o{` — «ноль или много». У каждой записи участника ровно одна заявка и один контрагент, а у новой заявки может пока не быть участников. Связь между участниками и карточками скоринга имеет кратность многие-ко-многим и реализуется через `participant_scoring`, чтобы один результат можно было использовать для разных ролей и заявок. У карточки может быть один результат после завершения и одна задача сбора документов. При создании карточки через UC-01 задача открывается в той же транзакции.

Все атрибуты на диаграмме обязательны. `PK` обозначает первичный ключ, `FK` — внешний, `UK` — уникальный. **U1** — уникальная комбинация заявки, контрагента и роли. **U2** — частичный уникальный индекс PostgreSQL, допускающий максимум одну карточку `InProgress` на контрагента. Одна пара «участник–скоринг» образует составной ключ таблицы связей. Аудит по этой паре ссылается на существующую связь. Правило «одна новая связь создаёт как минимум одну запись аудита» обеспечивает сервис в границах транзакции. Для учебного среза дата расчёта берётся в UTC.

## 5. Применение основных принципов разработки

| Принцип | Где применён | Фрагмент или ссылка | Что это даёт |
|---|---|---|---|
| **KISS** | Правило актуальности | [CalendarDayValidityPolicy.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/CalendarDayValidityPolicy.cs) — `elapsedDays is >= 0 and <= ValidityDays` | Одно сравнение на календарных датах явно задаёт обе границы периода действия |
| **YAGNI** | Данные результата и контракт запуска | [schema.sql](./Lab%20Work%20%E2%84%963/src/db/schema.sql), [ScoringEndpoint.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/ScoringEndpoint.cs) | Срез реализует запуск и повторное использование. Результат представлен датой и решением, которых достаточно для UC-01. Полный процесс оформления заключения предусмотрен в архитектуре ЛР № 2 |
| **DRY** | Общая часть после выбора карточки | [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs) — `await writer.LinkParticipantAsync(...)` | Новая и существующая карточки проходят один код записи связи и аудита |
| **SRP** | Граница HTTP, сценарий, правило и репозиторий | [ScoringEndpoint.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/ScoringEndpoint.cs), [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs), [PostgresScoringStore.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/PostgresScoringStore.cs) | Изменение HTTP-кода ответа затрагивает контроллер. Изменение SQL затрагивает репозиторий |
| **OCP** | Правило срока действия | [CalendarDayValidityPolicy.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/CalendarDayValidityPolicy.cs), [Program.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/Program.cs) — регистрация `IScoringValidityPolicy` | При согласовании другой политики её можно реализовать за тем же контрактом и подключить в точке сборки. Порядок запуска, связывания и аудита остаётся в сервисе |
| **LSP** | Часы в сервисе сценариев | [Program.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/Program.cs), [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs) — `clock.GetUtcNow()` | Системные часы и часы с фиксированной датой реализуют одинаковый контракт UTC. Сервис получает текущую дату через одну операцию, что позволяет воспроизводить пограничные даты при проверке |
| **ISP** | Контракты чтения и записи | [ScoringContracts.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/ScoringContracts.cs), [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs) — `FindReusableAsync(IScoringReader reader, ...)` | Поиску подходящей карточки доступны только операции чтения. Запись используется после выбора карточки |
| **DIP** | Зависимости прикладного сервиса | [RequestScoringService.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/RequestScoringService.cs), [Program.cs](./Lab%20Work%20%E2%84%963/src/Scoring.Api/Program.cs) | Сервис получает `IScoringStore` и `IScoringValidityPolicy` через конструктор. Реализация на Npgsql подключается при запуске API |

## 6. Дополнительные принципы разработки

| Принцип | Суть | Применимость и вывод |
|---|---|---|
| **BDUF** | Детализировать всю систему заранее | **Отклоняем.** C4 из ЛР № 2 задаёт границы, а таблицы и методы здесь детализированы для UC-01 и его подвариантов. Проектирование полного документооборота зависит от проверки контракта GreenData |
| **SoC** | Разделять независимые аспекты системы | **Применяем.** Контроллер отвечает за HTTP, сервис за последовательность шагов, политика за актуальность, репозиторий за транзакцию и SQL |
| **MVP** | Дать пользователям самый короткий законченный рабочий сценарий для обратной связи | **Применяем как следующий этап.** После подключения формы GreenData, проверки ролей и отображения статуса инициатор сможет провести пилот. Текущий код реализует серверную часть этого этапа |
| **PoC** | Проверить техническую гипотезу на узком эксперименте | **Применяем.** Эксперимент с двумя запросами из разных заявок проверяет, создаёт ли транзакция с блокировкой одну активную карточку для одного контрагента |

## 7. Запуск и проверка

[Инструкция запуска и примеры запросов](./Lab%20Work%20%E2%84%963/src/README.md)

Приложение использует ASP.NET Core на .NET 8, Npgsql и PostgreSQL. Оно слушает только `127.0.0.1:5080`. Учебные данные соответствуют трём ветвям UC-01. Вставки в карточку, задачу сбора документов, связь участника и аудит фиксируются одной транзакцией. Повторный запуск для той же пары использует существующую связь и сохраняет один экземпляр записи аудита о связывании.

### Результаты проверки

Исходники скомпилированы компилятором Roslyn из .NET SDK 8.0.428, приложение запущено с ASP.NET Core 8.0 и PostgreSQL 18.6. HTTP-запросы выполнены к локальному API, записи дополнительно проверены SQL-запросами.

| Сценарий | Фактический результат |
|---|---|
| D + 90 | 200, `ReusedResult`, карточка 501 |
| Два одновременных запроса из разных заявок | Один ответ 201 и один 200 с одинаковым ID. В БД одна активная карточка, одна задача сбора документов и две связи |
| Повтор запроса того же участника | 200 с прежним ID. Число связей и записей аудита сохранилось |
| D + 91 | 201, `Created`, новый ID |
| Участник относится к другой заявке или передан неположительный ID | 404 и 400 соответственно |
| Ошибка вставки аудита | 500. После отката карточка и связь отсутствуют в БД |
