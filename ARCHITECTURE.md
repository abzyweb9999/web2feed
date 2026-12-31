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
│   ├── HtmlBlocks.cs                    #   Structured HTML block types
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
│   ├── WebScrapingService.cs            #   HTML fetching + rule engine
│   ├── SchedulingService.cs             #   Background extraction scheduler
│   └── HtmlViewBuilderService.cs        #   HTML parser & native view builder
├── ViewModels/                          # MVVM ViewModels
│   ├── BaseViewModel.cs                 #   INotifyPropertyChanged base
│   ├── FeedViewModel.cs                 #   Feed page bindings
│   ├── RequestsViewModel.cs             #   Requests list bindings
│   ├── AddRequestViewModel.cs           #   New request form logic
│   ├── RequestDetailsViewModel.cs       #   Request detail/edit logic
│   ├── ResultDetailsViewModel.cs        #   Result detail view logic
│   └── SettingsViewModel.cs             #   Secure key settings
├── Views/                               # UI Layer (XAML + code-behind)
│   ├── HomePage.xaml(.cs)               #   Dashboard with quick actions
│   ├── FeedPage.xaml(.cs)               #   Card-based results feed
│   ├── RequestsListPage.xaml(.cs)       #   Manage extraction requests
│   ├── AddSourcePage.xaml(.cs)          #   Create new request wizard
│   ├── RequestDetailsPage.xaml(.cs)     #   Request details/edit/history
│   ├── ResultDetailsPage.xaml(.cs)      #   Single result details
│   └── SettingsPage.xaml(.cs)           #   API key and app settings
├── Converters/                          # XAML value converters
│   └── ValueConverters.cs               #   BoolToColor, StatusToColor
├── App.xaml(.cs)                        # Application class (DB init + scheduling)
├── AppShell.xaml(.cs)                   # Shell navigation + routing
├── MainPage.xaml(.cs)                   # Legacy template page (unused)
└── MauiProgram.cs                       # DI and startup configuration
```

## Core Architecture Layers

### 1. Presentation Layer (MVVM)
**Responsibility**: Display data and capture user interactions
**Status**: ✅ Implemented

**Components**:
- **Views**: 7 XAML UI screens with code-behind for DI and lifecycle
- **ViewModels**: 7 ViewModels (1 base + 6 domain) with INotifyPropertyChanged
- **Converters**: 3 value converters (BoolToActiveColor, BoolToActiveStatus, StatusToColor)
- **Bindings**: Manual INotifyPropertyChanged (no source generators)

**Key Views**:
- `HomePage`: Dashboard with statistics and quick action buttons
- `FeedPage`: Card-based results feed
- `RequestsListPage`: Manage extraction requests
- `AddSourcePage`: Create new requests
- `RequestDetailsPage`: Request details and manual run
- `ResultDetailsPage`: Result detail view
- `SettingsPage`: Secure Gemini API key entry

### 2. Domain Layer (Business Logic)
**Responsibility**: Core business logic, AI integration, orchestration, and scheduling
**Status**: ✅ Implemented

**Services**:

**ExtractionService** (Orchestrator) — `IExtractionService`
- Full pipeline: fetch HTML → workflow generation/recovery → apply rules → persist results
- Creates ExecutionLog entries with timing, counts, and error data
- Triggers recovery via GeminiIntegrationService
- Updates request LastRun timestamp after each run

**GeminiIntegrationService** (AI Integration) — `IGeminiIntegrationService`
- `GenerateWorkflowAsync()`: Builds extraction workflows from HTML and user intent
- `RecoverWorkflowAsync()`: Repairs broken workflows using error and HTML context
- Stores raw Gemini responses, confidence, and notes

**GeminiService** (Low-level API Client)
- Direct HTTP POST to Gemini REST API
- `GenerateTextAsync()`, `GenerateStructuredContentAsync<T>()`
- Extracts model output from Gemini response payload

**WebScrapingService** (Content Extraction) — `IWebScrapingService`
- `FetchHtmlAsync()`: HttpClient-based HTML fetching
- `ApplyRulesAsync()`: Rule engine using HtmlAgilityPack and Fizzler
- Supports tool-based pipeline execution and change detection

**HtmlViewBuilderService** (Structured Formatting) — `IHtmlViewBuilderService`
- `ParseHtml()`: Parses raw HTML strings into structured, platform-agnostic `HtmlContentBlock` elements
- `BuildViews()`: Maps lists of content blocks to native MAUI controls (`Label`, `Span`, `Frame`, `BoxView`, etc.) for rendering
- `DeserializeBlocks()`: Deserializes the JSON representation of structured blocks from SQLite

**SchedulingService** — `ISchedulingService`
- Background timer checks every 15 minutes
- Runs due active requests based on hourly/daily/weekly schedules

**DatabaseService** (Repository Facade) — `IDatabaseService`
- Aggregates repository access under a single interface
- Handles database initialization and entity operations

### 3. Data Layer (Persistence)
**Responsibility**: Manage data storage and retrieval
**Status**: ✅ Implemented

**Database**: SQLite via `sqlite-net-pcl`
- `AppDatabase.cs`: SQLiteAsyncConnection, table creation on startup
- **Migration System**: Robust `MigrateSchemaAsync` handles adding columns to existing tables without data loss.
- Database file: `aiapi.db3` in `FileSystem.AppDataDirectory`

**Repositories**:
- `BaseRepository<T>`: Generic CRUD operations
- `RequestRepository`: Active request queries
- `ResultRepository`: Result queries by request and unread status
- `WorkflowRepository`: Latest active workflow retrieval
- `LogRepository`: Execution logs per request

**Models**:
- `ExtractionRequest`
- `ExtractionWorkflow`
- `ExtractionResult` (includes `StructuredContent` for rich text blocks)
- `ExecutionLog`
- `HtmlContentBlock` (base class for `ParagraphBlock`, `HeaderBlock`, `ListBlock`, `ImageBlock`, `DividerBlock`)
- `RecipeResult` (legacy)

## Dependency Injection (MauiProgram.cs — Actual)

```csharp
builder.Services.AddSingleton<AppDatabase>(_ =>
    new AppDatabase(Path.Combine(FileSystem.AppDataDirectory, "aiapi.db3")));

builder.Services.AddSingleton<IRequestRepository, RequestRepository>();
builder.Services.AddSingleton<IResultRepository, ResultRepository>();
builder.Services.AddSingleton<IWorkflowRepository, WorkflowRepository>();
builder.Services.AddSingleton<ILogRepository, LogRepository>();
builder.Services.AddSingleton<IDatabaseService, DatabaseService>();

builder.Services.AddHttpClient("scraper");
builder.Services.AddSingleton<IWebScrapingService, WebScrapingService>();
builder.Services.AddSingleton<IHtmlViewBuilderService, HtmlViewBuilderService>();

builder.Services.AddSingleton<GeminiService>();
builder.Services.AddSingleton<IGeminiIntegrationService, GeminiIntegrationService>();
builder.Services.AddSingleton<IExtractionService, ExtractionService>();
builder.Services.AddSingleton<ISchedulingService, SchedulingService>();

builder.Services.AddTransient<FeedViewModel>();
builder.Services.AddTransient<RequestsViewModel>();
builder.Services.AddTransient<AddRequestViewModel>();
builder.Services.AddTransient<RequestDetailsViewModel>();
builder.Services.AddTransient<ResultDetailsViewModel>();
builder.Services.AddTransient<SettingsViewModel>();

builder.Services.AddTransient<HomePage>();
builder.Services.AddTransient<FeedPage>();
builder.Services.AddTransient<RequestsListPage>();
builder.Services.AddTransient<AddSourcePage>();
builder.Services.AddTransient<RequestDetailsPage>();
builder.Services.AddTransient<ResultDetailsPage>();
builder.Services.AddTransient<SettingsPage>();
```

## Notes
- `GeminiService`, `GeminiIntegrationService`, `ExtractionService`, and `SchedulingService` are all registered in DI.
- `SettingsPage` exists to capture and store the Gemini API key securely.
- `MainPage.xaml` remains in the project as a legacy template.
