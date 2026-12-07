# MyProject

Наскрізний проєкт з крос-платформного програмування.

## Предметна область

**Бібліотека**

Сутності:
- **Book** (видання) — книга з назвою, автором, ISBN, роком видання
- **BookCopy** (примірник) — конкретний екземпляр книги з інвентарним номером
- **Reader** (читач) — користувач бібліотеки з даними для реєстрації
- **Loan** (видача) — запис про видачу книги читачеві з датами видачі та повернення

Призначення: облік видач примірників книг читачам та їх повернень.

## Структура проєкту (після lab02)

```
MyProject/
├── .git/
├── .gitignore
├── MyProject.slnx
├── README.md
└── src/
    ├── Core/
    │   ├── Core.csproj
    │   └── EnvironmentInfo.cs
    └── Cli/
        ├── CLI.csproj
        └── Program.cs
```

Залежність одностороння: **Cli → Core**.

## Команди

```bash
dotnet build
dotnet run --project src/Cli
dotnet publish src/Cli -c Release -r win-x64 --self-contained true
dotnet publish src/Cli -c Release -r win-x64 --self-contained false
./src/Cli/bin/Release/net10.0/win-x64/publish/CLI.exe
```

## Порівняння режимів публікації

| RID | Режим | Розмір publish | Файлів | Потрібен runtime |
|-----|-------|----------------|--------|------------------|
| win-x64 | self-contained | 78 MB | ~200 | Ні |
| win-x64 | framework-dependent | 229 KB | ~200 | Так (.NET 10) |
| win-x64 | self-contained + SingleFile | 71 MB | 3 | Ні |
| win-x64 | self-contained + Trimmed | 20 MB | 31 | Ні |

**Self-contained** містить копію .NET runtime — застосунок працює без встановленого .NET, але займає багато місця.

**Framework-dependent** містить лише код і залежності — каталог малий, але на машині користувача має бути встановлений .NET 10.

**SingleFile** об'єднує всі `.dll` в один `.exe` — зручно копіювати, але перший запуск повільніший.

**Trimmed** видаляє невикористаний код — розмір менший у 4 рази, але небезпечний для коду з рефлексією.

## Multi-targeting Core

`Core.csproj` використовує `<TargetFrameworks>net8.0;net10.0</TargetFrameworks>`.

## Архітектура Core

- `EnvironmentReport` — record для даних.
- `EnvironmentInfo` — static class для поведінки.
- `DetectRid()` — вручну збирає RID.

## Додаткове завдання

```bash
dotnet run --project src/Cli -- --json
```
## Доменна модель (lab04)

### Сутності

**BookCopy** (примірник книги) — головна сутність зі станом IsIssued:

    public sealed class BookCopy
    {
        private bool _isIssued;
        public string Id { get; }
        public string Isbn { get; }
        public string Title { get; }
        public int Year { get; }
        public bool IsIssued => _isIssued;
        
        private BookCopy(...) { ... }              // приватний конструктор
        public static BookCopy Create(...) { }      // фабричний метод
        public void Issue() { ... }                 // видати
        public void Return() { ... }                // повернути
        public BookDto ToDto() => ...;
        public static BookCopy FromDto(BookDto dto) => ...;
    }

**Loan** (видача) — сутність з датами і станом IsClosed:

    public sealed class Loan
    {
        private DateTime? _returnedOn;
        public string Id { get; }
        public BookCopy Copy { get; }
        public string ReaderId { get; }
        public DateTime IssuedOn { get; }
        public DateTime? ReturnedOn => _returnedOn;
        public bool IsClosed => _returnedOn.HasValue;
        
        private Loan(...) { ... }                      // приватний конструктор
        public static Loan Open(...) { }                // фабричний метод
        public void Close(DateTime returnedOn) { ... }  // закрити
    }

### Перелік інваріантів

| № | Правило | Тип винятку | Де перевіряється |
|---|---------|-------------|------------------|
| 1 | Ідентифікатор примірника не порожній | ArgumentException | BookCopy.Create |
| 2 | ISBN не порожній | ArgumentException | BookCopy.Create |
| 3 | Назва не порожня | ArgumentException | BookCopy.Create |
| 4 | Рік у межах 1450...поточний | ArgumentOutOfRangeException | BookCopy.Create |
| 5 | Не видати вже виданий примірник | InvalidOperationException | BookCopy.Issue |
| 6 | Не повернути невиданий примірник | InvalidOperationException | BookCopy.Return |
| 7 | Ідентифікатор видачі не порожній | ArgumentException | Loan.Open |
| 8 | Примірник обов'язковий | ArgumentNullException | Loan.Open |
| 9 | Ідентифікатор читача не порожній | ArgumentException | Loan.Open |
| 10 | Не закрити вже закриту видачу | InvalidOperationException | Loan.Close |
| 11 | Дата повернення не раніше дати видачі | ArgumentOutOfRangeException | Loan.Close |

### Принципи

- **Інкапсуляція:** приватні поля (_isIssued, _returnedOn), публічні властивості лише для читання ({ get; }, => _field)
- **Фабричний метод:** BookCopy.Create і Loan.Open — єдині точки створення; конструктор приватний
- **Інваріанти:** перевіряються ДО зміни стану; якщо виняток — стан не змінюється
- **Типи винятків:** ArgumentException — для вхідних аргументів, InvalidOperationException — для стану, ArgumentOutOfRangeException — для діапазонів
- **Повідомлення:** містять ключ запису і конкретні числа, щоб зрозуміти причину без коду
- **Мапінг:** ToDto() / FromDto() — сутність ↔ DTO; FromDto проходить ТІ САМІ перевірки, що й Create

### Чим DTO відрізняється від сутності

**DTO** (BookDto) — це **формат даних** для зберігання і передачі (тиждень 3): record, без поведінки, без інваріантів.

**Сутність** (BookCopy) — це **модель з правилами**: class, приватні поля, методи з бізнес-назвами, інваріанти.

DTO — пасивний контейнер, сутність — активна модель, яка **сама гарантує коректність** свого стану.
### Інваріант, що охоплює дві сутності (додаткове завдання 2)

**Правило:** «Не видати примірник читачу, у якого вже 5 активних видач».

**Де:** `LoanService.OpenLoan` — сервіс, а не сутність.

**Чому НЕ в сутності:**

1. **Сутність `Loan` не знає про інші видачі** — вона описує одну видачу. Щоб перевірити ліміт, треба мати доступ до **всієї колекції видач** — це виходить за межі однієї сутності.

2. **Сутність `BookCopy` не знає про читача** — примірник не має посилання на `Reader`. Він не може перевірити, скільки видач у конкретного читача.

3. **Це координація між сутностями** — `LoanService` координує `Loan` + колекцію видач + ліміт. Це відповідальність сервісу.

4. **На тижні 5 з'явиться `CatalogService`** — він теж координуватиме операції. `LoanService` — заготовка під нього.

**Переваги сервісу:**
- ✅ Одна точка перевірки — не дублюється в Cli, Api, Blazor
- ✅ Легко змінити ліміт (`MaxActiveLoansPerReader`)
- ✅ Легко тестувати (можна передати різні колекції)
- ✅ Сутності залишаються простими (кожна відповідає за своє)

## Сервісний шар (lab05)

**Інтерфейс:** `IBookStore` — контракт сховища з методами `List`, `GetById`, `Add`, `Update`, `Remove`.

**Реалізації:**
- `InMemoryBookStore` — зберігає дані у `Dictionary` у пам'яті
- `FileBookStore` — зберігає дані у JSON-файлі `catalog.json`

**Сервіс:** `LendingService` — бізнес-операції `AddBook`, `IssueCopy`, `ReturnCopy`, `All`, `Find`.

**Схема залежностей:**
Cli → LendingService → IBookStore → InMemory | File

**Composition Root (у `Program.cs`):**

```csharp
IBookStore store = useFile
    ? new FileBookStore(dataPath)
    : new InMemoryBookStore(SampleData.Books());

var service = new LendingService(store);
```

Що зміниться на тижні 11 (БД): достатньо створити EfBookStore : IBookStore і змінити один рядок у Program.cs для вибору реалізації. LendingService при цьому не змінюється, оскільки залежить від інтерфейсу, а не від конкретного класу.
## Доменні події (lab06)

**Тип зміни:** `LibraryChangeKind` — `BookAdded`, `CopyIssued`, `CopyReturned`.
**Дані події:** `LibraryChangedEventArgs` — `CopyId`, `Kind`, `ReaderId`, `DueDate`, `At`.

**Сервіс:** `LendingService` має `event EventHandler<LibraryChangedEventArgs>? Changed`.
Подія піднімається методом `OnChanged` **після успішної зміни стану**. Якщо інваріант кинув виняток — подія не виникає.

**Підписники (у `Program.cs`):**
1. Локальний метод `OnLibraryChanged` — пише в консоль і в `logs/app.log`.
2. Лямбда `(_, _) => eventCount++` — лічильник зі замиканням.

**Відписка:** після `service.Changed -= OnLibraryChanged` операції виконуються, але повідомлення не пишуться (лічильник працює).

**Func:** метод `FindAll(Func<BookCopy, bool> predicate)` — пошук за предикатом.

**Лог-файл:** `logs/app.log` створюється через `Directory.CreateDirectory` + `Path.Combine(AppContext.BaseDirectory, "logs", "app.log")`.

## Звіти через LINQ (lab07)

### Сервіс звітів

У `src/Core/Reports/`:
- `BookReportLine` — record-DTO рядка звіту (Id, Title, Isbn, Year, Status)
- `GroupSummary` — record-DTO групи (Key, Count, Total)
- `ReportService` — усі LINQ-запити (Where, Select, GroupBy, OrderBy, Take, агрегати)

### Команди звітів у Cli

```bash
dotnet run --project src/Cli -- report-top      # Топ-5 найстаріших книг
dotnet run --project src/Cli -- report-low      # Книги до 1900 року
dotnet run --project src/Cli -- report-groups   # Групування за статусом
dotnet run --project src/Cli -- report-sum      # Підсумки (кількість, середній рік, найстаріша, найновіша)
dotnet run --project src/Cli -- report-deferred # Демонстрація відкладеного виконання
```

### Синтаксис запитів (додаткове завдання 3)

Я реалізував один і той самий звіт (групування за статусом) двома способами.

**1. Методний синтаксис (`ByStatus`):**
```csharp
source.GroupBy(b => b.Status.ToString())
      .Select(g => new GroupSummary(g.Key, g.Count(), g.Count()))
      .OrderByDescending(s => s.Count)
      .ToList();
```

**2. Синтаксис запитів (`ByStatusQuerySyntax`):**
```csharp
(from book in source
 group book by book.Status.ToString() into g
 orderby g.Count() descending
 select new GroupSummary(g.Key, g.Count(), g.Count()))
.ToList();
```

---

```markdown
**Порівняння читабельності:**

| Критерій | Методний синтаксис | Синтаксис запитів |
|----------|-------------------|-------------------|
| **Стиль** | Ланцюжок викликів | Схожий на SQL |
| **Групування (`GroupBy`)** | Менш очевидно | ✅ Дуже зрозуміло |
| **Фільтри та сортування** | ✅ Природно | Менш очевидно |
| **Кількість крапок і дужок** | Багато | Немає |

**Висновок:** для складного групування синтаксис запитів читається краще (він виглядає як природний SQL-запит). Для простих фільтрів і сортування — методний синтаксис зрозуміліший. Компілятор перекладає синтаксис запитів у ті самі виклики методів, тому результат ідентичний.

```
## Конфігурація та профілі

У проєкті реалізовано гнучку систему конфігурації, яка дозволяє змінювати налаштування без перекомпіляції коду. Налаштування зчитуються з файлів JSON та можуть бути перекриті змінними середовища.

### Профілі середовищ

| Параметр | Development (за замовчуванням) | Production |
| :--- | :--- | :--- |
| **Рівень логування** | `Debug` (детальний) | `Warning` (лише попередження та помилки) |
| **Розташування даних** | `data/books.json` (у папці збірки) | `C:\Users\ylana\AppData\Local\MyProject\data\books.json` (системний каталог) |
| **Секрети** | Зчитуються з `user-secrets` | Змінні середовища або Key Vault |

Перемикання між профілями здійснюється через змінну середовища `CROSSAPP_ENVIRONMENT`:
*   `CROSSAPP_ENVIRONMENT=Development` (або відсутність змінної)
*   `CROSSAPP_ENVIRONMENT=Production`

### Таблиця ключів конфігурації

| Ключ | Тип | Значення за замовчуванням | Джерело перекриття |
| :--- | :--- | :--- | :--- |
| `EnvironmentName` | `string` | `Development` | `CROSSAPP_ENVIRONMENT` |
| `Logging:MinimumLevel` | `string` | `Debug` / `Warning` | `appsettings.{Env}.json` |
| `Storage:DataPath` | `string` | `data` | `CROSSAPP_DATA_PATH`, `CROSSAPP_Storage__DataPath` |
| `Storage:FileName` | `string` | `books.json` | `CROSSAPP_Storage__FileName` |
| `Integration:ApiKey` | `secret` | — (відсутній у Git) | `user-secrets`, `CROSSAPP_Integration__ApiKey` |

*Примітка:* Для вкладених ключів у змінних середовища двокрапка `:` замінюється на подвійне підкреслення `__` (наприклад, `CROSSAPP_Storage__DataPath`). Префікс `CROSSAPP_` додається автоматично в коді.

### Приклади перевизначення через змінні середовища 

```bash
# Змінити шлях до даних
CROSSAPP_DATA_PATH="/c/Users/ylana/my_data" dotnet run --project src/Cli -- export --file

# Змінити рівень логування (через складений ключ)
CROSSAPP_Storage__FileName="my_books.json" dotnet run --project src/Cli -- export --file

# Перемкнути на Production
CROSSAPP_ENVIRONMENT="Production" dotnet run --project src/Cli -- export --file
```
## Лабораторна робота 10: HTTP API

### Запуск API

**bash dotnet run --project src/Api --urls http://localhost:5080 --environment Development **

Порт: http://localhost:5080

Scalar UI: http://localhost:5080/scalar/v1

### Приклади запитів (curl)

Створити книгу (POST):
**bash curl -i -X POST http://localhost:5080/api/books -H "Content-Type: application/json" -d '{"isbn":"111","title":"New Book","year":2024}' **

Отримати всі книги (GET):
**bash curl -i http://localhost:5080/api/books **

Отримати книгу за ID (GET):
**bash curl -i http://localhost:5080/api/books/{id} **

Оновити книгу (PUT):
**bash curl -i -X PUT http://localhost:5080/api/books/{id} -H "Content-Type: application/json" -d '{"isbn":"111","title":"Updated Book","year":2025}' **

Видалити книгу (DELETE):
**bash curl -i -X DELETE http://localhost:5080/api/books/{id} **

### Валідація та помилки
Якщо надіслати некоректні дані, сервер повертає 400 Bad Request.
Якщо книги з таким ID не існує — 404 Not Found.

## Лабораторна робота 11: EF Core + SQLite

### Міграції та база даних

```bash
# Створити міграцію
dotnet ef migrations add InitialName --project src/Infrastructure --startup-project src/Api

# Застосувати міграцію (створити таблиці)
dotnet ef database update --project src/Infrastructure --startup-project src/Api

# Видалити базу даних і відтворити заново
rm -f src/Api/data/app.db
dotnet ef database update --project src/Infrastructure --startup-project src/Api

## Лабораторна робота 12: Blazor Web Client

### Запуск проєкту (потрібно 2 термінали)

**Термінал 1 (API):**
```bash
dotnet run --project src/Api --urls http://localhost:5080 --environment Development
Термінал 2 (Web):

bash
dotnet run --project src/Web --urls http://localhost:5090
API: http://localhost:5080 (Документація Scalar: /scalar/v1)

Web UI: http://localhost:5090/books

Конфігурація та CORS
Базова адреса API задається у файлі src/Web/appsettings.json:

json
"Api": { "BaseUrl": "http://localhost:5080" }

У файлі src/Api/Program.cs налаштовано CORS (Cross-Origin Resource Sharing) для доступу з клієнта (порт 5090). Це потрібно для безпеки браузера, хоча в обраному режимі Blazor Server (InteractiveServer) запити виконуються на сервері, і CORS для них не застосовується. Ми використали режим Blazor Server, у якому код C# виконується на сервері, а браузер отримує оновлення через SignalR.