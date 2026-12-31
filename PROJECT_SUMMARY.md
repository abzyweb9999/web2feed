# AI Content Extractor — Project Summary

## 🎯 Project Overview

**AI Content Extractor** (Web2Feed) is a cross-platform mobile application built with .NET MAUI that transforms a website into an intelligent API using Google Gemini AI. Users define what they want from a website in natural language, and the app extracts, monitors, and delivers relevant content to a personalized news feed.

## 📁 What Has Been Built

### Documentation (8 files)
✅ **README.md** — Project overview, tech stack, roadmap
✅ **FEATURES.md** — Feature specifications and implementation status
✅ **ARCHITECTURE.md** — Technical architecture and DI wiring
✅ **SETUP_GUIDE.md** — Developer guide and remaining work
✅ **PROJECT_SUMMARY.md** — Executive overview and status
✅ **SCREEN_WALKTHROUGH.md** — UI/UX screen flow and navigation
✅ **DELIVERABLES.md** — Deliverables checklist
✅ **PROMPT_CONTEXT.md** — AI assistant project context

### User Interface (7 XAML screens + code-behind)
✅ **HomePage.xaml** — Dashboard with quick actions
✅ **FeedPage.xaml** — Card-based results feed
✅ **RequestsListPage.xaml** — Manage extraction requests
✅ **AddSourcePage.xaml** — Create new extraction requests
✅ **RequestDetailsPage.xaml** — View/edit request details and history
✅ **ResultDetailsPage.xaml** — View individual result details
✅ **SettingsPage.xaml** — Gemini API key and app settings

### MVVM ViewModels (7 C# files)
✅ **BaseViewModel.cs** — INotifyPropertyChanged base
✅ **FeedViewModel.cs** — Feed loading and actions
✅ **RequestsViewModel.cs** — Request list and toggles
✅ **AddRequestViewModel.cs** — Form validation and save flow
✅ **RequestDetailsViewModel.cs** — Request detail and manual execution
✅ **ResultDetailsViewModel.cs** — Result detail and related results
✅ **SettingsViewModel.cs** — Secure key storage settings

### Data Models (6 C# classes)
✅ **ExtractionRequest.cs** — User request configuration
✅ **ExtractionWorkflow.cs** — AI-generation workflow rules
✅ **ExtractionResult.cs** — Extracted content with metadata (includes StructuredContent)
✅ **ExecutionLog.cs** — Execution history and monitoring
✅ **HtmlBlocks.cs** — Structured content block models
✅ **RecipeResult.cs** — Legacy Gemini test model

### Data Layer (3 C# files)
✅ **AppDatabase.cs** — SQLiteAsyncConnection and table init
✅ **IRepositories.cs** — Repository interfaces
✅ **Repositories.cs** — BaseRepository + concrete repos

### Services (7 C# files)
✅ **DatabaseService.cs** — Repository facade
✅ **GeminiService.cs** — Gemini REST API client
✅ **GeminiIntegrationService.cs** — Workflow generation and recovery
✅ **ExtractionService.cs** — Full extraction pipeline orchestrator
✅ **WebScrapingService.cs** — HTML fetch and rule engine
✅ **SchedulingService.cs** — Background extraction scheduler
✅ **HtmlViewBuilderService.cs** — Structured HTML parser and view builder

### Infrastructure
✅ **ValueConverters.cs** — 9 XAML value converters
✅ **App.xaml(.cs)** — Database init and scheduler startup
✅ **AppShell.xaml(.cs)** — Flyout navigation and routes
✅ **MauiProgram.cs** — Dependency injection configuration

## 🏗️ Architecture Overview

### Three-Layer Architecture
```
┌─────────────────────────────────────────┐
│ Presentation Layer (XAML + ViewModels)  │
├─────────────────────────────────────────┤
│ Domain Layer (Services)                │
├─────────────────────────────────────────┤
│ Data Layer (SQLite + Migrations)       │
└─────────────────────────────────────────┘
       External: Gemini REST API
```

### Core Workflow
```
1. User Input (URL + Type + Goal/Selector)
   ↓
2. Save to SQLite
   ↓
3. Branch: AI Extraction OR Change Detection
   ↓
4. AI workflow (Gemini) OR Baseline establish
   ↓
5. Apply rules and persist results
   ↓
6. Feed display (AI, CHANGE, or BASE badges)
   ↓
7. Scheduler runs due requests
   ↓
8. Auto-migrations keep database up-to-date
```

## 🛠️ Technology Stack (Actual)

| Layer | Technology | Status |
|-------|-----------|--------|
| **Framework** | .NET MAUI (.NET 8) | ✅ |
| **Language** | C# + XAML | ✅ |
| **UI Pattern** | MVVM (manual INotifyPropertyChanged) | ✅ |
| **Database** | SQLite (sqlite-net-pcl 1.9.172) | ✅ |
| **Migration** | Custom `AddColumnIfMissing` system | ✅ |
| **AI API** | Google Gemini 2.5 Flash (REST) | ✅ |
| **HTTP** | HttpClient + IHttpClientFactory | ✅ |
| **JSON** | System.Text.Json | ✅ |
| **HTML Parsing** | HtmlAgilityPack (1.12.4) + Fizzler | ✅ |
| **Scheduling** | SchedulingService timer | ✅ |
| **Secure Storage** | MAUI SecureStorage | ✅ |

## 🔄 Key Features — Status

### Implemented ✅
1. **Request Management** — Create, edit, delete extraction requests
2. **AI Extraction Rules** — Gemini generates workflows for data extraction
3. **Dedicated Change Detection** — Hardcoded pipeline for monitoring updates
4. **Baseline Snapshotting** — Automatic feed entry for initial website state
5. **Self-Healing Recovery** — Gemini repairs broken AI workflows
6. **Results Feed** — Card-based feed with AI/CHANGE/BASE badges
7. **Result Details** — Detail view with metadata and actions
8. **Structured Content Rendering** — Dynamic generation of HTML content blocks via native controls
9. **Line-by-line Change Diffs** — Before vs. After code difference viewer for monitored updates
10. **Execution History** — Track extraction runs and errors
11. **Auto-Migration System** — Database schema updates without data loss
12. **MVVM Data Binding** — ViewModels wired with INotifyPropertyChanged
13. **Shell Navigation** — Flyout menu with Feed, Dashboard, Requests, Settings
14. **Secure Settings** — API key stored securely via SecureStorage
15. **Scheduling** — Background scheduler for due requests
16. **Rule Engine** — HtmlAgilityPack-based extraction pipeline

### In Progress 🔨
17. **Dashboard analytics** — HomePage stats require live wiring
18. **Notifications** — Not implemented yet
19. **Search / Filter** — Not implemented yet
20. **Export results** — Not implemented yet

## 📊 Implementation Coverage

```
Category                   Status      Coverage
──────────────────────────────────────────────
UI Screens                 ✅ Done      100%
ViewModels                 ✅ Done      100%
Data Models                ✅ Done      100%
Database Layer             ✅ Done      100%
Navigation                 ✅ Done      100%
DI Configuration           ✅ Done      100%
Gemini Integration         ✅ Done      100%
Extraction Pipeline        ✅ Done      100%
Background Scheduling      ✅ Done      100%
```

## 🚀 Remaining Work (Priority Order)

### 🔴 High Priority
1. Populate HomePage with real database statistics
2. Add search and filter for feed and request list
3. Add result and failure notifications
4. Add result export (CSV/JSON)

### 🟡 Medium Priority
5. Improve retry policies and error handling
6. Remove legacy MainPage.xaml and RecipeResult.cs

### 🟢 Lower Priority
7. Add analytics dashboard
8. Add cloud sync and workflow sharing

## 📝 Notes
- All UI screens are wired to ViewModels and DI
- Database initialization runs on app startup
- Gemini API key is stored in SecureStorage and managed via Settings
- Scheduler is active and checks due requests automatically
- `MainPage.xaml` remains as a legacy template file

---

**Status**: ✅ Core platform implemented — polish work remains
**Next**: Wire HomePage analytics, add notifications, enable export
**Date**: June 23, 2026
