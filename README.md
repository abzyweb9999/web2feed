# AI Content Extractor

## Overview

**AI Content Extractor** (Web2Feed) is a cross-platform application built with **.NET MAUI** that transforms any website into an intelligent API using AI-powered automation. Users define what they want from a website in natural language, and the app uses Google's Gemini AI to intelligently extract, monitor, and deliver relevant content to a personalized news feed.

## Core Concept

Instead of manually writing scrapers or APIs for each website, users simply:
1. Tell the app what they want from a website (plain English)
2. The app reads the website content
3. Sends it to Gemini AI with the user's request
4. Gemini returns a set of extraction rules the app can execute
5. The app automatically extracts the content and saves it in a personalized feed
6. These workflows run on a schedule to monitor for updates
7. If extraction breaks (website changes), the app self-heals via Gemini

## Key Features

- **Natural Language Requests**: Users describe what they want in plain English
- **AI-Powered Extraction**: Gemini AI creates extraction workflows based on website structure
- **Automated Monitoring**: Scheduled execution of extraction workflows
- **Self-Healing Logic**: When extraction fails, the app automatically asks Gemini to fix the approach
- **Unified Feed**: All extracted content appears in a scrollable, card-based news feed
- **Workflow Management**: Users can view, edit, and manage their extraction requests
- **History & Tracking**: Full execution history with status, error details, and performance metrics

## Use Cases

- **Corporate News Monitoring**: Extract news from company websites automatically
- **Doctor's Holiday Updates**: Monitor clinic websites for holiday closures
- **Job Boards**: Track new job postings on specific websites
- **Product Releases**: Get notified when new products are added to websites
- **Real Estate**: Monitor property listings for new additions
- **Sports Results**: Extract scores and results from various sports websites
- **Price Tracking**: Monitor prices across e-commerce sites

## Technical Stack

| Layer | Technology | Status |
|-------|-----------|--------|
| **Language** | C# | ✅ |
| **Framework** | .NET MAUI (.NET 8) | ✅ |
| **UI** | XAML + MVVM | ✅ |
| **Database** | SQLite (sqlite-net-pcl) | ✅ |
| **AI** | Google Gemini API (REST) | ✅ |
| **HTTP** | HttpClient + IHttpClientFactory | ✅ |
| **HTML Parsing** | HtmlAgilityPack (1.12.4) | ✅ Installed |
| **Scheduling** | Native APIs / WorkManager | 📋 Not yet implemented |

## How It Works — User Flow

```
User Input → Website Content → Gemini AI → Extraction Rules → App Execution → Feed
                                    ↓
                          (Error handling & Self-Healing)
```

### Detailed Flow

1. **User Creates Request**
   - User enters website URL
   - User describes what they want to extract
   - User sets extraction schedule (one-time, daily, hourly, etc.)

2. **First Extraction**
   - App fetches website content via HttpClient
   - Sends HTML + user intent to Gemini API
   - Gemini analyses page structure and returns extraction rules (CSS selectors, etc.)

3. **App Executes Workflow**
   - Fetches website HTML
   - Applies extraction rules
   - Parses and formats results
   - Stores in SQLite database
   - Adds to user's feed

4. **Scheduled Re-execution**
   - App runs job at scheduled intervals
   - Extracts new content
   - Compares with previous results
   - Alerts user to changes

5. **Error Recovery (Self-Healing)**
   - If extraction fails → Send error + previous workflow to Gemini
   - Gemini suggests updated extraction rules (new workflow version)
   - App deactivates broken workflow and retries with the new one

## Architecture

See [ARCHITECTURE.md](ARCHITECTURE.md) for detailed technical architecture.

See [FEATURES.md](FEATURES.md) for detailed feature specifications.

## Development Roadmap

### Phase 1 (Core Infrastructure) ✅
- [x] UI screens (6 XAML views with code-behind)
- [x] Data models (5 C# classes)
- [x] MVVM ViewModels (6 ViewModels)
- [x] SQLite database layer (sqlite-net-pcl)
- [x] Repository pattern (4 repositories + interfaces)
- [x] DI configuration (MauiProgram.cs)
- [x] Navigation (Shell + Flyout + routing)
- [x] Value converters for UI bindings
- [x] DatabaseService facade

### Phase 2 (AI & Extraction) 🔨 In Progress
- [x] Gemini API client (GeminiService — REST + JSON)
- [x] GeminiIntegrationService (prompt templates, workflow generation, error recovery)
- [x] ExtractionService orchestrator (full pipeline skeleton)
- [x] WebScrapingService — HTML fetching (HttpClient)
- [ ] WebScrapingService — Rule application (HtmlAgilityPack ✅ installed, logic pending)
- [ ] SchedulingService — Background job execution

### Phase 3 (Polish & Production)
- [ ] Full HtmlAgilityPack CSS/XPath extraction engine
- [ ] Retry policies (Polly)
- [ ] Notifications on new results
- [ ] Search and filter in feed
- [ ] Export results (CSV, JSON)

### Phase 4 (Advanced)
- [ ] Advanced scheduling (cron syntax)
- [ ] Analytics dashboard
- [ ] Cloud sync
- [ ] Machine learning optimizations
- [ ] Public sharing of workflows

## Getting Started

### Prerequisites
- .NET 8 SDK
- Visual Studio 2022+ with MAUI workload

### Running the App
```bash
# Windows
dotnet build -t:Run -f net8.0-windows10.0.19041.0

# Android
dotnet build -t:Run -f net8.0-android

# iOS (macOS only)
dotnet build -t:Run -f net8.0-ios
```

### NuGet Packages (Installed)
- `Microsoft.Maui.Controls`
- `sqlite-net-pcl` (1.9.172)
- `SQLitePCLRaw.bundle_green` (2.1.8)
- `Microsoft.Extensions.Http` (8.0.1)
- `Microsoft.Extensions.Logging.Debug` (8.0.1)
- `HtmlAgilityPack` (1.12.4)

## License

(To be determined)
