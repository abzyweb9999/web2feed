# Setup & Implementation Guide

## What Has Been Built

### 📋 Documentation Files (8 files)

1. **README.md** — Project overview, features, tech stack, roadmap
2. **FEATURES.md** — Detailed feature specifications with implementation status
3. **ARCHITECTURE.md** — Technical architecture, data models, data flows
4. **SETUP_GUIDE.md** — This file
5. **PROJECT_SUMMARY.md** — Executive overview and status
6. **SCREEN_WALKTHROUGH.md** — UI/UX detailed screen mockups and flows
7. **DELIVERABLES.md** — Deliverables checklist
8. **PROMPT_CONTEXT.md** — AI-assistant project context

### 🎨 UI Screens (6 XAML + 6 code-behind = 12 files)

All screens are fully designed with a dark theme following mobile UX best practices:

#### Main Navigation Screens
- **HomePage.xaml** — Dashboard with statistics and quick actions
- **FeedPage.xaml** — Card-based scrollable feed of extracted results
- **RequestsListPage.xaml** — List of all requests with status and counts

#### Detail/Action Screens
- **AddSourcePage.xaml** — Wizard to create new extraction requests
- **RequestDetailsPage.xaml** — View/edit request configuration and history
- **ResultDetailsPage.xaml** — Detailed view of a single extraction result

### 🧠 ViewModels (6 files) ✅

All ViewModels are implemented with full data binding support:

1. **BaseViewModel.cs** — INotifyPropertyChanged, IsBusy, ErrorMessage, Title
2. **FeedViewModel.cs** — LoadResults, ToggleFavorite, MarkRead
3. **RequestsViewModel.cs** — LoadRequests, DeleteRequest, ToggleActive
4. **AddRequestViewModel.cs** — URL validation, Save, Clear, schedule selection
5. **RequestDetailsViewModel.cs** — Load by ID, Save, Delete, ToggleActive, execution history
6. **ResultDetailsViewModel.cs** — Load by ID, related results, additional fields, ToggleFavorite

### 📦 Data Models (5 files) ✅

1. **ExtractionRequest.cs** — URL, description, schedule, timestamps, active status, notes
2. **ExtractionWorkflow.cs** — Extraction rules JSON, version, confidence, AI response
3. **ExtractionResult.cs** — Extracted data, title/description/content/link/image, read/favorite/duplicate
4. **ExecutionLog.cs** — Status, errors, timing, counts, retry info, HTTP status
5. **RecipeResult.cs** — Legacy test model (from early Gemini experiments)

### 💾 Data Layer (3 files) ✅

1. **AppDatabase.cs** — SQLiteAsyncConnection, table creation on startup
2. **IRepositories.cs** — 4 repository interfaces (IRepository<T> base + domain-specific)
3. **Repositories.cs** — BaseRepository<T> + 4 concrete implementations

### ⚙️ Services (5 files) ✅ Mostly

1. **DatabaseService.cs** — ✅ Facade aggregating all 4 repositories
2. **GeminiService.cs** — ✅ Low-level REST API client (direct HTTP to Gemini)
3. **GeminiIntegrationService.cs** — ✅ Domain-level AI integration with prompt templates
4. **ExtractionService.cs** — ✅ Full extraction pipeline orchestrator
5. **WebScrapingService.cs** — 🔨 HTML fetching works, rule application is stub

### 🔧 Converters (1 file) ✅

1. **ValueConverters.cs** — BoolToActiveColorConverter, BoolToActiveStatusConverter, StatusToColorConverter

### 🗺️ Navigation (AppShell) ✅

```
Shell (Flyout)
  ├─ Dashboard → HomePage (Route: "home")
  ├─ Feed → FeedPage (Route: "feed")
  ├─ Requests → RequestsListPage (Route: "requests")
  └─ Registered Routes:
      ├─ AddSourcePage
      ├─ RequestDetailsPage
      └─ ResultDetailsPage
```

## Project Structure (Complete)

```
AiApiApp/
├── Views/
│   ├── HomePage.xaml(.cs)              ✅ Dashboard
│   ├── FeedPage.xaml(.cs)              ✅ Results Feed
│   ├── RequestsListPage.xaml(.cs)      ✅ Manage Requests
│   ├── AddSourcePage.xaml(.cs)         ✅ Create Request
│   ├── RequestDetailsPage.xaml(.cs)    ✅ Request Details
│   └── ResultDetailsPage.xaml(.cs)     ✅ Result Details
├── ViewModels/
│   ├── BaseViewModel.cs               ✅ INotifyPropertyChanged base
│   ├── FeedViewModel.cs               ✅ Feed bindings
│   ├── RequestsViewModel.cs           ✅ Requests list bindings
│   ├── AddRequestViewModel.cs         ✅ New request form
│   ├── RequestDetailsViewModel.cs     ✅ Request edit/history
│   └── ResultDetailsViewModel.cs      ✅ Result detail view
├── Models/
│   ├── ExtractionRequest.cs           ✅ User request config
│   ├── ExtractionWorkflow.cs          ✅ AI extraction rules
│   ├── ExtractionResult.cs            ✅ Extracted content
│   ├── ExecutionLog.cs                ✅ Execution history
│   └── RecipeResult.cs                ✅ Legacy test model
├── Data/
│   ├── AppDatabase.cs                 ✅ SQLite connection
│   ├── IRepositories.cs               ✅ Repository interfaces
│   └── Repositories.cs                ✅ Repository implementations
├── Services/
│   ├── DatabaseService.cs             ✅ Repository facade
│   ├── GeminiService.cs               ✅ Gemini REST client
│   ├── GeminiIntegrationService.cs    ✅ AI workflow generation
│   ├── ExtractionService.cs           ✅ Pipeline orchestrator
│   └── WebScrapingService.cs          🔨 Fetch ✅ / Apply 📋
├── Converters/
│   └── ValueConverters.cs             ✅ 3 value converters
├── App.xaml(.cs)                      ✅ DB init on startup
├── AppShell.xaml(.cs)                 ✅ Navigation
├── MainPage.xaml(.cs)                 ⚠️ Legacy (unused)
└── MauiProgram.cs                     ✅ DI config
```

## Remaining Work (Priority Order)

### 🔴 Critical — Wire Up Missing DI Registrations
The following services exist but are NOT registered in `MauiProgram.cs`:
```csharp
// Add these to MauiProgram.cs:
builder.Services.AddSingleton<GeminiService>();
builder.Services.AddSingleton<IGeminiIntegrationService, GeminiIntegrationService>();
builder.Services.AddSingleton<IExtractionService, ExtractionService>();
```

### 🟠 High Priority — Complete Web Scraping
1. ~~Install HtmlAgilityPack~~ ✅ Installed (1.12.4)
2. Implement `WebScrapingService.ApplyRulesAsync()`:
   - Parse `ExtractionWorkflow.ExtractionRules` JSON
   - Apply CSS selectors / XPath via HtmlAgilityPack
   - Return list of extracted data dictionaries

### 🟡 Medium Priority — Wire Extraction to UI
1. Connect "Run Extraction Now" button (RequestDetailsPage) to `ExtractionService.RunAsync()`
2. Add "Generate Extraction Plan" flow in AddSourcePage after saving
3. Populate HomePage dashboard with real statistics from database

### 🟢 Lower Priority — Background Scheduling
1. Create `SchedulingService` with `ISchedulingService` interface
2. Implement Android WorkManager integration
3. Register in DI and wire to request schedule configuration

### 🔵 Nice to Have
- Move API key from hardcoded string to secure configuration
- Add retry policies with Polly
- Add notifications on new results
- Remove legacy `MainPage.xaml` and `RecipeResult.cs`
- Add search/filter to FeedPage

## NuGet Packages

### Currently Installed
| Package | Version | Purpose |
|---------|---------|---------|
| Microsoft.Maui.Controls | (MauiVersion) | UI framework |
| Microsoft.Maui.Controls.Compatibility | (MauiVersion) | Compatibility layer |
| Microsoft.Extensions.Logging.Debug | 8.0.1 | Debug logging |
| sqlite-net-pcl | 1.9.172 | SQLite ORM |
| SQLitePCLRaw.bundle_green | 2.1.8 | SQLite native bindings |
| Microsoft.Extensions.Http | 8.0.1 | IHttpClientFactory |
| HtmlAgilityPack | 1.12.4 | CSS/XPath HTML parsing |

### Needed (Not Yet Installed)
| Package | Purpose |
|---------|---------|
| Polly | Retry/timeout policies (optional) |

> **Note**: HtmlAgilityPack was moved to the Installed table above (1.12.4).

## Running the App

```bash
# Windows
dotnet build -t:Run -f net8.0-windows10.0.19041.0

# Android
dotnet build -t:Run -f net8.0-android

# iOS (macOS only)
dotnet build -t:Run -f net8.0-ios
```

## Key Design Decisions

### 1. MVVM Pattern (Manual)
- **Why**: Standard MAUI pattern for separation of concerns
- **Implementation**: Hand-rolled INotifyPropertyChanged (no CommunityToolkit source generators)
- **Note**: ViewModels use `SetProperty()` helper and `Command` / `Command<T>`

### 2. Repository Pattern with Generic Base
- **Why**: DRY CRUD operations, easy to add domain-specific queries
- **Implementation**: `BaseRepository<T>` provides GetAll/GetById/Add/Update/Delete

### 3. SQLite via sqlite-net-pcl (NOT Entity Framework Core)
- **Why**: Lightweight, simpler API, better MAUI support
- **Implementation**: `SQLiteAsyncConnection`, attribute-based table creation
- **Trade-off**: No FK constraints, no migrations — tables auto-created

### 4. DatabaseService Facade
- **Why**: ViewModels only need one dependency instead of four repositories
- **Implementation**: `IDatabaseService.Requests`, `.Results`, `.Workflows`, `.Logs`

### 5. Dual Gemini Services
- **Why**: Separation between HTTP transport and domain logic
- **GeminiService**: Raw REST API calls, response parsing
- **GeminiIntegrationService**: Prompt templates, workflow construction, error recovery

### 6. Direct Gemini REST API (No SDK)
- **Why**: The Google.GenerativeAI NuGet wasn't used — direct HTTP gives full control
- **Implementation**: POST to `generativelanguage.googleapis.com`, manual JSON parsing

## Color Scheme & Styling

### Colors Used (Dark Theme)
- **Background**: Dark blue (#0A0E27) / near-black surfaces
- **Cards**: Dark surface (#1A1A1A)
- **Accent**: Blue (#6C63FF and related)
- **Success**: Green (#4CAF50, #2A7F3A)
- **Warning**: Orange (#FF9800, #FFB81C)
- **Error**: Red (#F44336, #C41D3B)
- **Text**: White/light gray hierarchy

## Configuration & API Keys

### Gemini API Key
- **Current**: Hardcoded in `GeminiService.cs` (⚠️ should be moved)
- **Model**: `gemini-2.5-flash`
- **Endpoint**: `https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash:generateContent`

### Recommended Approach
1. Create `appsettings.json` or use MAUI SecureStorage
2. Load API key at runtime
3. Never commit keys to source control

---

**Status**: ✅ Core infrastructure complete — ViewModels, Database, Services, Navigation all built
**Next Action**: Register missing services in DI, implement WebScrapingService.ApplyRulesAsync()
