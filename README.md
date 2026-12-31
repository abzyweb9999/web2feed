# AI Content Extractor

## Overview

**AI Content Extractor** (Web2Feed) is a cross-platform application built with **.NET MAUI** that transforms any website into an intelligent API using AI-powered automation. Users define what they want from a website in natural language, and the app uses Google's Gemini AI to extract, monitor, and deliver relevant content to a personalized news feed.

## Core Concept

Instead of manually writing scrapers or APIs for each website, users simply:
1. Tell the app what they want from a website (plain English)
2. The app reads the website content
3. Sends it to Gemini AI with the user's request
4. Gemini returns a set of extraction rules the app can execute locally
5. The app extracts the content and saves it in a personalized feed
6. A scheduler runs due requests in the background
7. If extraction breaks, the app self-heals via Gemini recovery

## Key Features

- **Natural Language Requests**: Users describe extraction goals in plain English
- **AI-Powered Extraction**: Gemini AI generates structured extraction workflows
- **Automated Monitoring**: Background scheduler runs due requests hourly, daily, or weekly
- **Self-Healing Logic**: Failed workflows are recovered automatically via Gemini
- **Structured Content Parsing**: HTML content is structurally parsed into clean blocks (Paragraphs, Headers, Lists, Images, Dividers) for clean platform-agnostic presentation
- **Dynamic HTML Rendering**: Parsed HTML blocks are dynamically rendered as native MAUI controls in the UI
- **Smart Change Comparison**: Generates and stores a line-by-line differences view (Before vs. After) when page updates are detected
- **Unified Feed**: Extracted content is displayed in a scrollable feed
- **Workflow Management**: Users can create, edit, and manage extraction requests
- **History & Tracking**: Execution history with status, errors, and timing
- **Secure API Keys**: Gemini key storage via MAUI SecureStorage and a Settings page

## Use Cases

- **Corporate News Monitoring**: Track new content from company websites
- **Doctor's Holiday Updates**: Monitor clinic site changes or holiday notices
- **Job Boards**: Detect new job postings automatically
- **Product Releases**: Watch for new product pages and announcements
- **Real Estate**: Follow new listings or changes on property sites
- **Sports Results**: Extract scores, schedules, and updates
- **Price Tracking**: Monitor product prices and availability

## Technical Stack

| Layer | Technology | Status |
|-------|-----------|--------|
| **Language** | C# | ✅ |
| **Framework** | .NET MAUI (.NET 8) | ✅ |
| **UI** | XAML + MVVM | ✅ |
| **Database** | SQLite (sqlite-net-pcl) | ✅ |
| **AI** | Google Gemini API (REST) | ✅ |
| **HTTP** | HttpClient + IHttpClientFactory | ✅ |
| **HTML Parsing** | HtmlAgilityPack + Fizzler | ✅ |
| **HTML Rendering** | Custom HtmlViewBuilderService (native MAUI controls) | ✅ |
| **Scheduling** | SchedulingService timer | ✅ |
| **Secure Storage** | MAUI SecureStorage | ✅ |

## How It Works — User Flow

```
User Input → Website Content → Gemini AI → Extraction Rules → App Execution → Feed
                                    ↓
                          (Error handling & Self-Healing)
```

### Detailed Flow

1. **User Creates Request**
   - Enter a website URL
   - Describe what to extract
   - Choose a schedule (hourly, daily, weekly)

2. **First Extraction**
   - App fetches website HTML
   - Sends HTML + user intent to Gemini
   - Gemini returns extraction workflow JSON

3. **App Executes Workflow**
   - App applies the workflow locally using HtmlAgilityPack
   - HTML content is parsed into structured blocks by `HtmlViewBuilderService`
   - Results (including JSON-serialized structured content) are saved to SQLite
   - New items appear in the feed, and tapping them displays native MAUI controls dynamically built from the structured blocks

4. **Scheduled Re-execution**
   - SchedulingService checks due active requests every 15 minutes
   - Due requests are run automatically
   - New or changed content is added to the feed (with before/after diffs generated for changed content)

5. **Error Recovery**
   - Failed extractions trigger Gemini recovery
   - Broken workflows are replaced with corrected rules
   - The system retries extraction with the recovered workflow

6. **Secure Settings**
   - API key storage is handled in Settings via SecureStorage
   - Settings page provides a safe place to manage the Gemini key

## Architecture

See [ARCHITECTURE.md](ARCHITECTURE.md) for detailed architecture and service wiring.

## Development Roadmap

### Phase 1 (Core Infrastructure) ✅
- [x] UI screens (7 XAML views with code-behind)
- [x] Data models (5 C# classes)
- [x] MVVM ViewModels (7 ViewModels)
- [x] SQLite database layer (sqlite-net-pcl)
- [x] Repository pattern (4 repositories + interfaces)
- [x] DI configuration (MauiProgram.cs)
- [x] Navigation (Shell + Flyout + routing)
- [x] Value converters for UI bindings
- [x] DatabaseService facade

### Phase 2 (AI & Extraction) ✅
- [x] Gemini API client (GeminiService — REST + JSON)
- [x] GeminiIntegrationService (workflow generation + recovery)
- [x] ExtractionService orchestrator
- [x] WebScrapingService — HTML fetching and rule application
- [x] SchedulingService — background execution
- [x] Settings page with SecureStorage API key storage

### Phase 3 (Polish & Production)
- [x] Structured HTML parsing & dynamic rendering
- [x] Line-by-line before/after change diff generation
- [ ] Retry policies (Polly)
- [ ] Notifications on new results
- [ ] Search and filter in feed
- [ ] Export results (CSV, JSON)
- [ ] HomePage dashboard with live statistics

### Phase 4 (Advanced)
- [ ] Advanced scheduling (custom cron syntax)
- [ ] Analytics dashboard
- [ ] Cloud sync
- [ ] Workflow sharing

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
- `Fizzler.Systems.HtmlAgilityPack`

## License

(To be determined)
