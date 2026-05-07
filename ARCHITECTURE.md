# Architecture - AI Content Extractor

The application follows a modular, layered architecture designed to handle dynamic web extraction and AI-driven automation using .NET MAUI for cross-platform support (Android, iOS, macOS, Windows).

## Project Structure

```
AiApiApp/
├── Models/                          # Data models
│   ├── ExtractionRequest.cs
│   ├── ExtractionWorkflow.cs
│   ├── ExtractionResult.cs
│   └── ExecutionLog.cs
├── Services/                        # Business logic layer
│   ├── ExtractionService.cs
│   ├── GeminiIntegrationService.cs
│   ├── WebScrapingService.cs
│   ├── SchedulingService.cs
│   └── DatabaseService.cs
├── Views/                           # UI Layer (XAML)
│   ├── MainFeedView.xaml
│   ├── RequestsListView.xaml
│   ├── AddRequestView.xaml
│   └── RequestDetailsView.xaml
├── ViewModels/                      # MVVM ViewModels
│   ├── FeedViewModel.cs
│   ├── RequestsViewModel.cs
│   ├── AddRequestViewModel.cs
│   └── BaseViewModel.cs
├── Data/                            # Database layer
│   ├── AppDatabase.cs
│   ├── Repositories/
│   │   ├── RequestRepository.cs
│   │   ├── ResultRepository.cs
│   │   └── WorkflowRepository.cs
│   └── Migrations/
├── App.xaml(.cs)                    # Application class
├── AppShell.xaml                    # Navigation shell
└── MauiProgram.cs                   # DI and startup configuration
```

## Core Architecture Layers

### 1. Presentation Layer (MVVM)
**Responsibility**: Display data and capture user interactions

**Components**:
- **Views**: XAML UI definitions (MainFeedView, AddRequestView, etc.)
- **ViewModels**: Handle state, commands, and business logic orchestration
- **Bindings**: MVVM Toolkit INotifyPropertyChanged for data binding

**Key Views**:
- `MainFeedView`: Instagram-style scrollable feed of extracted results
- `RequestsListView`: Manage all extraction requests
- `AddRequestView`: Wizard for creating new requests
- `RequestDetailsView`: View/edit single request configuration

### 2. Domain Layer (Business Logic)
**Responsibility**: Core business logic and data validation

**Services**:

**ExtractionService** (Orchestrator)
- Main coordination point for extractions
- Calls WebScrapingService to fetch content
- Calls GeminiIntegrationService for rules
- Saves results via ResultRepository
- Manages error recovery workflow

**GeminiIntegrationService** (AI Integration)
- Send requests: `{ url, htmlContent, userDescription, previousRules?, error? }`
- Receive responses: Extraction rules in JSON format
- Handle API errors with retry policies
- Generate rules on first run, update rules on failures

**WebScrapingService** (Content Extraction)
- Fetch website content via HttpClient
- Parse HTML using HtmlAgilityPack
- Apply extraction rules (CSS selectors, XPath, regex)
- Transform and format extracted data
- Handle timeouts and network errors

**SchedulingService** (Background Jobs)
- Register extraction jobs with WorkManager (Android)
- Support schedules: hourly, daily, weekly, custom cron
- Trigger ExtractionService at scheduled times
- Respect battery/network constraints

### 3. Data Layer (Persistence)
**Responsibility**: Manage all data storage and retrieval

**Repositories** (Repository Pattern):
- `RequestRepository`: CRUD for ExtractionRequest
- `ResultRepository`: Store and query ExtractionResult
- `WorkflowRepository`: Manage ExtractionWorkflow versions
- `LogRepository`: Track ExecutionLog history

**Database** (SQLite via Entity Framework Core):
- Embedded SQLite database
- Automatic migrations
- Foreign key constraints
- Indexes on frequently queried columns (RequestId, ExtractedAt)

**Models**:
```
ExtractionRequest
├── id (PK)
├── websiteUrl
├── description (user's intent)
├── schedule (cron expression)
├── createdAt
├── isActive

ExtractionWorkflow
├── id (PK)
├── requestId (FK)
├── extractionRules (JSON)
├── version
├── updatedAt

ExtractionResult
├── id (PK)
├── requestId (FK)
├── extractedData (JSON)
├── extractedAt
├── isNew
├── isFavorited

ExecutionLog
├── id (PK)
├── requestId (FK)
├── status (SUCCESS, FAILED, PARTIAL)
├── error
├── startTime
├── endTime
```

## Data Flows

### Create New Request
```
User enters URL + Description
    ↓
AddRequestViewModel.SaveRequest()
    ↓
RequestRepository.AddAsync() → SQLite
    ↓
ExtractionService.ExecuteFirstExtraction()
    ├─ WebScrapingService.FetchContent(url)
    ├─ GeminiIntegrationService.GenerateRules(html, description)
    ├─ WorkflowRepository.AddAsync()
    └─ [Proceed to extraction]
```

### Scheduled Extraction
```
SchedulingService triggers job
    ↓
ExtractionService.Execute(requestId)
    ├─ WebScrapingService.FetchContent()
    ├─ WorkflowRepository.Get() [load cached rules]
    ├─ WebScrapingService.ApplyRules()
    ├─ ResultRepository.AddAsync()
    └─ FeedViewModel notified via INotifyPropertyChanged
        ↓
    MainFeedView re-renders with new results
```

### Error Recovery
```
Extraction fails → Exception thrown
    ↓
ExecutionLog.AddAsync(error)
    ↓
GeminiIntegrationService.UpdateRules(
    requestId,
    originalDescription,
    previousError,
    errorDetails
)
    ↓
WorkflowRepository.UpdateAsync() [new rules version]
    ↓
ExtractionService.Retry()
    ↓
[Continue extraction with updated rules]
```

### Feed Display
```
User opens MainFeedView
    ↓
FeedViewModel.LoadResults()
    ↓
ResultRepository.GetAllOrderedByDateAsync()
    ↓
ObservableCollection populated
    ↓
Binding engine renders items
    ↓
User scrolls → Virtual scrolling loads more
```

## Dependency Injection (DI)

**Configured in**: MauiProgram.cs

```csharp
builder
    .AddScoped<IExtractionService, ExtractionService>()
    .AddScoped<IGeminiService, GeminiIntegrationService>()
    .AddScoped<IWebScrapingService, WebScrapingService>()
    .AddScoped<ISchedulingService, SchedulingService>()
    // Repositories
    .AddScoped<IRequestRepository, RequestRepository>()
    .AddScoped<IResultRepository, ResultRepository>()
    // Database
    .AddScoped<AppDatabase>()
    // ViewModels
    .AddScoped<FeedViewModel>()
    .AddScoped<RequestsViewModel>()
    // Views
    .AddScoped<MainFeedView>()
    .AddScoped<RequestsListView>()
```

## Navigation Architecture

**AppShell.xaml** defines:
```
├── FlyoutItem (Main)
│   └── Tab: Feed
│   └── Tab: Requests
└── Flyout menu:
    ├── Add Request
    ├── Settings
    └── About
```

Routes:
- `/feed` → MainFeedView
- `/requests` → RequestsListView
- `/request/add` → AddRequestView
- `/request/{id}` → RequestDetailsView
- `/result/{id}` → ResultDetailsView

## Tech Stack

| Layer | Technology | Purpose |
|-------|-----------|---------|
| **UI Framework** | .NET MAUI | Cross-platform (Android, iOS, macOS, Windows) |
| **UI Markup** | XAML | Declarative UI |
| **UI Patterns** | MVVM Toolkit | Property binding, commands |
| **Database** | SQLite + EF Core | Local data persistence |
| **JSON** | Newtonsoft.Json | Serialization |
| **HTTP** | HttpClient | Network requests |
| **HTML Parsing** | HtmlAgilityPack | CSS/XPath selectors |
| **AI API** | Google.GenerativeAI | Gemini integration |
| **Resilience** | Polly | Retry/timeout policies |
| **Scheduling** | Native APIs | Background job execution |

## Error Handling Strategy

### Network/Timeout Errors
- Retry with exponential backoff (Polly)
- Max 3 retries with 1s, 2s, 4s delays
- Log failures to ExecutionLog

### Gemini API Errors
- Rate limit (429) → Queue for later retry
- Invalid input → Log and notify user in UI
- Connection error → Retry with backoff

### Extraction Errors
- CSS selector not found → Trigger error recovery
- Empty results → Mark as partial, log warning
- Timeout during parsing → Fallback to simpler selectors

### Database Errors
- Constraint violation → Log error, skip record
- Deadlock → Retry transaction
- Disk full → Show user notification

## Performance Optimizations

1. **Virtual Scrolling**: MainFeedView loads items on-demand
2. **Database Indexing**: Indexes on (RequestId, ExtractedAt)
3. **Result Caching**: Keep results in memory (paginated)
4. **Lazy Loading**: Load extraction workflows on demand
5. **Batch Operations**: Batch multiple result inserts
6. **Connection Pooling**: Reuse SqliteConnection instances
7. **Concurrent Limits**: Max 2 concurrent extractions to avoid resource exhaustion

## Security Considerations

1. **API Key Storage**: Use secure configuration, never hardcode
2. **HTTPS Only**: All HTTP requests must use HTTPS
3. **Input Validation**: Validate URLs before requests
4. **HTML Sanitization**: Remove scripts before storing HTML
5. **Dependency Updates**: Regular NuGet package updates
6. **User Privacy**: Don't share extracted data without consent

## Deployment & Distribution

### Android
- Target API 31+
- Build as AAP for Google Play
- Requires Gemini API key in app config

### iOS
- Target iOS 14+
- Build for App Store
- Same API key configuration

### Beta Testing
- Use AppCenter or TestFlight for distribution
- Collect crash logs and feedback

## Future Enhancements

- Multi-account support
- Cloud backup/sync of requests
- API endpoint for third-party integration
- Advanced filtering in feed (by date, source, etc.)
- Export results (CSV, JSON, PDF)
