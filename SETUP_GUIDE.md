# Setup & Implementation Guide

## What Has Been Built

### 📋 Documentation Files (8 files)

1. **README.md** — Project overview, features, tech stack, roadmap
2. **FEATURES.md** — Detailed feature specifications with implementation status
3. **ARCHITECTURE.md** — Technical architecture, data models, data flows
4. **SETUP_GUIDE.md** — Developer guide and current status
5. **PROJECT_SUMMARY.md** — Executive overview and status
6. **SCREEN_WALKTHROUGH.md** — UI/UX screen mockups and flows
7. **DELIVERABLES.md** — Deliverables checklist
8. **PROMPT_CONTEXT.md** — AI-assistant project context

### 🎨 UI Screens (7 XAML + 7 code-behind = 14 files)

All screens are implemented with a dark mobile-focused UI and MVVM wiring:

#### Main Navigation Screens
- **HomePage.xaml** — Dashboard with quick actions
- **FeedPage.xaml** — Card-based scrollable feed
- **RequestsListPage.xaml** — Manage extraction requests

#### Detail/Action Screens
- **AddSourcePage.xaml** — Create new extraction requests
- **RequestDetailsPage.xaml** — View/edit request configuration and history
- **ResultDetailsPage.xaml** — Detailed result view
- **SettingsPage.xaml** — Gemini API key and app settings

### 🧠 ViewModels (7 files) ✅

All ViewModels are implemented with full data binding support:

1. **BaseViewModel.cs** — INotifyPropertyChanged, IsBusy, ErrorMessage, Title
2. **FeedViewModel.cs** — Load results, toggle favorites, mark read
3. **RequestsViewModel.cs** — Load requests, delete, toggle active
4. **AddRequestViewModel.cs** — Form validation, save, test run, commit
5. **RequestDetailsViewModel.cs** — Load request by ID, manual run, history
6. **ResultDetailsViewModel.cs** — Load result detail and related items
7. **SettingsViewModel.cs** — Manage secure Gemini API key storage

### 📦 Data Models (6 files) ✅

1. **ExtractionRequest.cs** — URL, description, schedule, status, notes
2. **ExtractionWorkflow.cs** — AI-generated extraction rules and metadata
3. **ExtractionResult.cs** — Extracted item data, metadata (includes StructuredContent column), duplicate flags
4. **ExecutionLog.cs** — Extraction history, timing, status, hashes
5. **HtmlBlocks.cs** — Structured content block types (Paragraphs, Spans, Lists, etc.)
6. **RecipeResult.cs** — Legacy Gemini test model

### 💾 Data Layer (3 files) ✅

1. **AppDatabase.cs** — SQLiteAsyncConnection, table creation on startup
2. **IRepositories.cs** — Domain repository interfaces
3. **Repositories.cs** — Generic base repository and concrete repos

### ⚙️ Services (7 files) ✅

1. **DatabaseService.cs** — Repository facade and database initialization
2. **GeminiService.cs** — Gemini REST client and SecureStorage key retrieval
3. **GeminiIntegrationService.cs** — AI workflow generation and recovery
4. **ExtractionService.cs** — Pipeline orchestration and result persistence
5. **WebScrapingService.cs** — HTML fetch and extraction rule execution
6. **SchedulingService.cs** — Background due-request scheduler
7. **HtmlViewBuilderService.cs** — Structured HTML content parser and dynamic MAUI view builder

### 🔧 Converters (1 file) ✅

1. **ValueConverters.cs** — BoolToActiveColorConverter, BoolToActiveStatusConverter, StatusToColorConverter

### 🗺️ Navigation (AppShell) ✅

- Flyout menu includes Feed, Dashboard, Requests, Settings
- Routes registered for AddSourcePage, RequestDetailsPage, ResultDetailsPage

## Project Structure (Complete)

```
AiApiApp/
├── Views/
│   ├── HomePage.xaml(.cs)
│   ├── FeedPage.xaml(.cs)
│   ├── RequestsListPage.xaml(.cs)
│   ├── AddSourcePage.xaml(.cs)
│   ├── RequestDetailsPage.xaml(.cs)
│   ├── ResultDetailsPage.xaml(.cs)
│   └── SettingsPage.xaml(.cs)
├── ViewModels/
│   ├── BaseViewModel.cs
│   ├── FeedViewModel.cs
│   ├── RequestsViewModel.cs
│   ├── AddRequestViewModel.cs
│   ├── RequestDetailsViewModel.cs
│   ├── ResultDetailsViewModel.cs
│   └── SettingsViewModel.cs
├── Models/
│   ├── ExtractionRequest.cs
│   ├── ExtractionWorkflow.cs
│   ├── ExtractionResult.cs
│   ├── ExecutionLog.cs
│   ├── HtmlBlocks.cs
│   └── RecipeResult.cs
├── Data/
│   ├── AppDatabase.cs
│   ├── IRepositories.cs
│   └── Repositories.cs
├── Services/
│   ├── DatabaseService.cs
│   ├── GeminiService.cs
│   ├── GeminiIntegrationService.cs
│   ├── ExtractionService.cs
│   ├── WebScrapingService.cs
│   ├── SchedulingService.cs
│   └── HtmlViewBuilderService.cs
├── Converters/
│   └── ValueConverters.cs
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
├── MainPage.xaml(.cs)  ← legacy
└── MauiProgram.cs
```

## Remaining Work (Priority Order)

### 🔴 Critical
- Wire HomePage dashboard to real database statistics
- Add feed/request search and filtering
- Add result and failure notifications

### 🟠 High Priority
- Export results (CSV/JSON)
- Improve scheduler behavior (custom schedules)
- Remove legacy `MainPage.xaml` and `RecipeResult.cs`

### 🟡 Medium Priority
- Add retry policies with Polly
- Add raw AI output / debugging utilities
- Improve extraction recovery UX

## NuGet Packages

### Currently Installed
- `Microsoft.Maui.Controls`
- `sqlite-net-pcl` (1.9.172)
- `SQLitePCLRaw.bundle_green` (2.1.8)
- `Microsoft.Extensions.Http` (8.0.1)
- `Microsoft.Extensions.Logging.Debug` (8.0.1)
- `HtmlAgilityPack` (1.12.4)
- `Fizzler.Systems.HtmlAgilityPack`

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

### 1. Manual MVVM
- Hand-rolled INotifyPropertyChanged
- Commands and binding logic implemented explicitly

### 2. Repository Pattern
- Generic base repository for CRUD
- Domain-specific repositories for request, result, workflow, log queries

### 3. SQLite via sqlite-net-pcl
- Lightweight local persistence
- No EF Core, no migrations
- Auto-created tables on startup

### 4. Secure Gemini Key Storage
- Gemini API key stored in MAUI SecureStorage
- Managed through Settings page

### 5. Background Scheduling
- `SchedulingService` checks due active requests every 15 minutes
- Supports hourly, daily, weekly intervals
