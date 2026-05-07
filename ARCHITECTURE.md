# Architecture — AI Content Extractor (Web2Feed)

The application follows a modular, layered architecture designed to handle dynamic web extraction and AI-driven automation using .NET MAUI for cross-platform support (Android, iOS, macOS, Windows).

## Project Structure (Actual)

```
AiApiApp/
├── Models/                              # Data models (SQLite entities)
│   ├── ExtractionRequest.cs             #   User request configuration
│   ├── ExtractionWorkflow.cs            #   AI-generated extraction rules
│   ├── ExtractionResult.cs              #   Extracted content results
│   ├── ExecutionLog.cs                  #   Execution history/monitoring
│   └── RecipeResult.cs                  #   Legacy Gemini test model
├── Data/                                # Database layer (sqlite-net-pcl)
│   ├── AppDatabase.cs                   #   SQLite connection + table creation
│   ├── IRepositories.cs                 #   Repository interfaces (4 repos)
│   └── Repositories.cs                  #   Concrete repo implementations
├── Services/                            # Business logic layer
│   ├── DatabaseService.cs               #   Facade over all 4 repositories
│   ├── GeminiService.cs                 #   Low-level Gemini REST API client
│   ├── GeminiIntegrationService.cs      #   Domain-level AI integration
│   ├── ExtractionService.cs             #   Orchestrator (full pipeline)
│   └── WebScrapingService.cs            #   HTML fetching + rule stub
├── ViewModels/                          # MVVM ViewModels
│   ├── BaseViewModel.cs                 #   INotifyPropertyChanged base
│   ├── FeedViewModel.cs                 #   Feed page bindings
│   ├── RequestsViewModel.cs             #   Requests list bindings
│   ├── AddRequestViewModel.cs           #   New request form logic
│   ├── RequestDetailsViewModel.cs       #   Request detail/edit logic
│   └── ResultDetailsViewModel.cs        #   Result detail view logic
├── Views/                               # UI Layer (XAML + code-behind)
│   ├── HomePage.xaml(.cs)               #   Dashboard with quick actions
│   ├── FeedPage.xaml(.cs)               #   Card-based results feed
│   ├── RequestsListPage.xaml(.cs)       #   Manage extraction requests
│   ├── AddSourcePage.xaml(.cs)          #   Create new request wizard
│   ├── RequestDetailsPage.xaml(.cs)     #   Request details/edit/history
│   └── ResultDetailsPage.xaml(.cs)      #   Single result details
├── Converters/                          # XAML value converters
│   └── ValueConverters.cs               #   BoolToColor, StatusToColor
├── App.xaml(.cs)                        # Application class (DB init)
├── AppShell.xaml(.cs)                   # Shell navigation + routing
├── MainPage.xaml(.cs)                   # Legacy template page (unused)
└── MauiProgram.cs                       # DI and startup configuration
```

## Core Architecture Layers

### 1. Presentation Layer (MVVM)
**Responsibility**: Display data and capture user interactions
**Status**: ✅ Implemented

**Components**:
- **Views**: 6 XAML UI screens with code-behind for DI and lifecycle
- **ViewModels**: 6 ViewModels (1 base + 5 domain) with INotifyPropertyChanged
- **Converters**: 3 value converters (BoolToActiveColor, BoolToActiveStatus, StatusToColor)
- **Bindings**: Manual INotifyPropertyChanged (not MVVM Toolkit source generators)

**Key Views**:
- `HomePage`: Dashboard with statistics and quick action buttons
- `FeedPage`: Card-based scrollable feed of extracted results
- `RequestsListPage`: Manage all extraction requests with swipe actions
- `AddSourcePage`: Wizard for creating new requests with URL validation
- `RequestDetailsPage`: View/edit single request configuration and execution history
- `ResultDetailsPage`: Full result details with related results and metadata

### 2. Domain Layer (Business Logic)
**Responsibility**: Core business logic, AI integration, and orchestration
**Status**: ✅ Mostly implemented (WebScrapingService rule application is stub)

**Services**:

**ExtractionService** (Orchestrator) — `IExtractionService`
- Full pipeline: fetch HTML → get/generate workflow → apply rules → persist results
- Creates ExecutionLog entries with timing, counts, and error info
- Triggers error recovery via GeminiIntegrationService
- Updates request LastRun timestamp after each run

**GeminiIntegrationService** (AI Integration) — `IGeminiIntegrationService`
- `GenerateWorkflowAsync()`: Creates extraction rules from HTML + user intent
- `RecoverWorkflowAsync()`: Fixes broken rules using error context
- Prompt templates with HTML truncation (15–20K chars)
- Strips markdown fences from Gemini responses
- Parses confidence scores from JSON responses

**GeminiService** (Low-level API Client) — no interface
- Direct HTTP POST to Gemini REST API (gemini-2.5-flash model)
- `GenerateTextAsync()`: Basic text prompt → string response
- `GenerateStructuredContentAsync<T>()`: JSON schema-constrained responses
- Response parsing: extracts text from `candidates[0].content.parts[0].text`

**WebScrapingService** (Content Extraction) — `IWebScrapingService`
- `FetchHtmlAsync()`: ✅ Implemented (HttpClient via IHttpClientFactory, 30s timeout)
- `ApplyRulesAsync()`: 🔨 Stub — returns empty list (HtmlAgilityPack installed, logic pending)

**DatabaseService** (Repository Facade) — `IDatabaseService`
- Aggregates all 4 repositories under one interface
- Provides `InitialiseAsync()` to create SQLite tables on startup

**NOT YET IMPLEMENTED**:
- `SchedulingService` — Background job scheduling (WorkManager / native APIs)

### 3. Data Layer (Persistence)
**Responsibility**: Manage all data storage and retrieval
**Status**: ✅ Implemented

**Database**: SQLite via `sqlite-net-pcl` (NOT Entity Framework Core)
- `AppDatabase.cs`: Manages SQLiteAsyncConnection, creates tables on startup
- Database file: `aiapi.db3` in `FileSystem.AppDataDirectory`
- Tables created via `CreateTableAsync<T>()` — no manual migrations

**Repositories** (Repository Pattern with generic base):
- `BaseRepository<T>`: Generic CRUD (GetAll, GetById, Add, Update, Delete)
- `RequestRepository`: + `GetActiveAsync()` — active requests only
- `ResultRepository`: + `GetByRequestIdAsync()`, `GetUnreadAsync()`
- `WorkflowRepository`: + `GetActiveByRequestIdAsync()` — latest active workflow
- `LogRepository`: + `GetByRequestIdAsync()` — logs per request

**Models** (SQLite entities):
```
ExtractionRequest
├── Id (PK, auto-increment)
├── WebsiteUrl
├── Description (user's intent)
├── Schedule (cron/simple: "daily", "hourly", etc.)
├── CreatedAt, LastModified, LastRun
├── IsActive
└── Notes (optional)

ExtractionWorkflow
├── Id (PK)
├── RequestId (FK → ExtractionRequest)
├── ExtractionRules (JSON — CSS selectors, XPath, etc.)
├── Version (incremented on recovery)
├── AiResponse (raw Gemini response, for debugging)
├── LastErrorInfo (error context for recovery)
├── CreatedAt, UpdatedAt
├── ConfidenceScore (0–100)
└── IsActive

ExtractionResult
├── Id (PK)
├── RequestId (FK → ExtractionRequest)
├── ExtractedData (JSON — raw extracted key-value data)
├── Title, Description, Content, Link, ImageUrl
├── RawHtmlSnapshot (optional, for debugging)
├── ExtractedAt
├── IsNew, IsFavorited, IsRead
├── ConfidenceScore (0–100)
├── IsDuplicate, DuplicateOfId
├── Tags, UserNotes
└── (no FK constraints — sqlite-net-pcl limitation)

ExecutionLog
├── Id (PK)
├── RequestId (FK → ExtractionRequest)
├── Status ("SUCCESS" | "FAILED" | "PARTIAL")
├── ErrorMessage, ErrorStackTrace
├── StartTime, EndTime, DurationMs (computed)
├── ResultsCount, NewResultsCount
├── IsScheduled (auto vs manual)
├── WorkflowVersion
├── RetryCount, ErrorRecoveryTriggered
├── Notes, ResponseSizeBytes, HttpStatusCode
```

## Data Flows

### Create New Request
```
User enters URL + Description + Schedule
    ↓
AddRequestViewModel.SaveAsync()
    ├─ Validates URL (must be http/https)
    ├─ Creates ExtractionRequest object
    └─ RequestRepository.AddAsync() → SQLite
    ↓
SaveSucceeded = true → View navigates back
```

### Extraction Pipeline (ExtractionService.RunAsync)
```
ExtractionService.RunAsync(request)
    ├─ WebScrapingService.FetchHtmlAsync(url)     → raw HTML
    ├─ WorkflowRepository.GetActiveByRequestId()  → cached rules?
    │   └─ if null: GeminiIntegration.GenerateWorkflowAsync()
    │                WorkflowRepository.AddAsync()
    ├─ WebScrapingService.ApplyRulesAsync()        → [stub]
    ├─ foreach raw result:
    │   └─ ResultRepository.AddAsync(ExtractionResult)
    ├─ LogRepository.AddAsync(ExecutionLog)
    └─ RequestRepository.UpdateAsync(request.LastRun)
```

### Error Recovery (Self-Healing)
```
Extraction fails → ExtractionService catches exception
    ↓
ExecutionLog saved with Status=FAILED
    ↓
ExtractionService.RecoverAsync()
    ├─ WorkflowRepository.GetActiveByRequestId()
    ├─ Deactivate broken workflow (IsActive=false)
    ├─ WebScrapingService.FetchHtmlAsync() → fresh HTML
    ├─ GeminiIntegration.RecoverWorkflowAsync(
    │       request, brokenWorkflow, failedLog, html)
    └─ WorkflowRepository.AddAsync(recoveredWorkflow)
        → new version, IsActive=true
```

### Feed Display
```
User opens FeedPage
    ↓
FeedViewModel.LoadResultsAsync()
    ↓
DatabaseService.Results.GetAllAsync()
    ↓
Filter: !IsDuplicate, OrderByDescending(ExtractedAt)
    ↓
ObservableCollection<ExtractionResult> → XAML binding
```

## Dependency Injection (MauiProgram.cs — Actual)

```csharp
// ── Data Layer ──────────────────────────────────────────
builder.Services.AddSingleton<AppDatabase>(_ =>
    new AppDatabase(Path.Combine(FileSystem.AppDataDirectory, "aiapi.db3")));

builder.Services.AddSingleton<IRequestRepository,  RequestRepository>();
builder.Services.AddSingleton<IResultRepository,   ResultRepository>();
builder.Services.AddSingleton<IWorkflowRepository, WorkflowRepository>();
builder.Services.AddSingleton<ILogRepository,      LogRepository>();
builder.Services.AddSingleton<IDatabaseService,    DatabaseService>();

// ── HTTP / Scraping ─────────────────────────────────────
builder.Services.AddHttpClient("scraper");
builder.Services.AddSingleton<IWebScrapingService, WebScrapingService>();

// ── ViewModels ──────────────────────────────────────────
builder.Services.AddTransient<FeedViewModel>();
builder.Services.AddTransient<RequestsViewModel>();
builder.Services.AddTransient<AddRequestViewModel>();
builder.Services.AddTransient<RequestDetailsViewModel>();
builder.Services.AddTransient<ResultDetailsViewModel>();

// ── Views ───────────────────────────────────────────────
builder.Services.AddTransient<HomePage>();
builder.Services.AddTransient<FeedPage>();
builder.Services.AddTransient<RequestsListPage>();
builder.Services.AddTransient<AddSourcePage>();
builder.Services.AddTransient<RequestDetailsPage>();
builder.Services.AddTransient<ResultDetailsPage>();
```

**⚠️ NOT YET REGISTERED** (exist as code but not in DI):
- `GeminiService`
- `IGeminiIntegrationService` / `GeminiIntegrationService`
- `IExtractionService` / `ExtractionService`

## Navigation Architecture

**AppShell.xaml** defines:
```
├── FlyoutItem: Dashboard
│   └── ShellContent → HomePage (Route: "home")
├── FlyoutItem: Feed
│   └── ShellContent → FeedPage (Route: "feed")
├── FlyoutItem: Requests
│   └── ShellContent → RequestsListPage (Route: "requests")
└── Registered Routes (AppShell.xaml.cs):
    ├── AddSourcePage
    ├── RequestDetailsPage
    └── ResultDetailsPage
```

Navigation uses `///` absolute routing prefix for Shell navigation.

## Tech Stack (Actual)

| Layer | Technology | Package | Status |
|-------|-----------|---------|--------|
| **UI Framework** | .NET MAUI (.NET 8) | Microsoft.Maui.Controls | ✅ Installed |
| **UI Markup** | XAML | (built-in) | ✅ |
| **UI Pattern** | MVVM (manual INotifyPropertyChanged) | (hand-rolled) | ✅ |
| **Database** | SQLite | sqlite-net-pcl 1.9.172 | ✅ Installed |
| **SQLite Native** | SQLitePCLRaw | SQLitePCLRaw.bundle_green 2.1.8 | ✅ Installed |
| **HTTP Factory** | IHttpClientFactory | Microsoft.Extensions.Http 8.0.1 | ✅ Installed |
| **AI API** | Google Gemini (REST) | Direct HttpClient (no SDK) | ✅ Working |
| **HTML Parsing** | HtmlAgilityPack | HtmlAgilityPack 1.12.4 | ✅ Installed |
| **Resilience** | Polly | — | ❌ Not installed |
| **JSON** | System.Text.Json | (built-in) | ✅ |

## Error Handling Strategy

### Current Implementation
- **ExtractionService**: Try/catch around full pipeline, logs to ExecutionLog
- **ViewModels**: Try/catch with `ErrorMessage` property for UI display
- **GeminiService**: Logs HTTP errors to Console, returns null on failure
- **WebScrapingService**: `EnsureSuccessStatusCode()` throws on HTTP errors

### Planned (Phase 3)
- Retry with exponential backoff (Polly)
- Rate limit handling (429 → queue for retry)
- Timeout policies for HTML fetching
- Batch result insertion

## Security Considerations

1. **API Key**: Currently hardcoded in GeminiService.cs — needs to move to secure storage
2. **HTTPS Only**: All HTTP requests use HTTPS
3. **Input Validation**: URL validation in AddRequestViewModel (http/https scheme check)
4. **HTML Truncation**: Gemini prompts truncate HTML to 15–20K chars to avoid abuse

## Performance Optimizations

1. **Singleton Repositories**: Data layer uses Singleton lifetime (shared connection)
2. **Transient ViewModels**: Fresh VM instances per page navigation
3. **Database Init on Startup**: Tables created once via `App.xaml.cs`
4. **HTML Truncation**: Limits context sent to Gemini API

## Future Enhancements

- Multi-account support
- Cloud backup/sync of requests
- API endpoint for third-party integration
- Advanced filtering in feed (by date, source, etc.)
- Export results (CSV, JSON, PDF)
- SchedulingService for background extractions
