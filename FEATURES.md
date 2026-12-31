# Features Specification

## Core Features

### 1. Request Management

#### Add New Request ✅ Implemented
- **Screen**: AddSourcePage.xaml
- **ViewModel**: AddRequestViewModel.cs
- **User Input**:
  - Website URL (validated: must be http/https)
  - **Request Type**: Choose between "AI Assisted Extraction" or "Change Detection"
  - Natural language description (for AI Extraction only)
  - Optional CSS Selector (for Change Detection scoping)
  - Schedule preferences (hourly, daily, weekly)
  - Optional notes
- **Output**:
  - Performs a "Test Run" to validate the URL and rules.
  - **Establish Baseline**: For Change Detection, saves an initial snapshot to the Feed.
  - Saves ExtractionRequest to SQLite database
  - Sets `SaveSucceeded` flag → View navigates back
- **Validation**: URL scheme check, non-empty fields, CanExecute binding

#### View Requests ✅ Implemented
- **Screen**: RequestsListPage.xaml
- **ViewModel**: RequestsViewModel.cs
- **Shows**:
  - List of all extraction requests (sorted by creation date, newest first)
  - Status (active/paused) via BoolToActiveStatusConverter
  - Website URL and user's description
  - Active count and total count
- **Actions**:
  - Toggle active/paused
  - Delete request
  - Navigate to RequestDetailsPage
  - Navigate to AddSourcePage

#### View/Edit Request Details ✅ Implemented
- **Screen**: RequestDetailsPage.xaml
- **ViewModel**: RequestDetailsViewModel.cs
- **Shows**:
  - Full request configuration (URL, Type, Goal/Selector, schedule)
  - Status with color indicator
  - Results count and success count
  - Execution history (ExecutionLog list)
  - Relative last-run time
- **Actions**:
  - Save changes
  - Delete request
  - Toggle active/paused
  - Run extraction manually

### 2. Gemini Integration ✅ Implemented

#### AI-Powered Extraction Rule Generation
- **Service**: GeminiIntegrationService.cs + GeminiService.cs
- **Input**: Website HTML + user description
- **Output**: ExtractionWorkflow with structured extraction rules
- **Model**: Gemini 2.5 Flash via REST API
- **Response Handling**: Strips markdown fences, parses JSON, stores raw AI response
- **Optimization**: AI pipelines are focused exclusively on data extraction (`css_selector`); change detection is handled via a dedicated request type.

#### Error Recovery (Self-Healing) ✅ Implemented
- **Service**: GeminiIntegrationService.RecoverWorkflowAsync()
- When extraction fails:
  - Send original request, broken workflow, error details, and fresh HTML to Gemini
  - Gemini returns corrected extraction rules
  - Old workflow is deactivated, new version saved
  - Workflow version increments

### 3. Content Extraction Engine ✅ Implemented

#### Dedicated Change Detection (Non-AI) ✅ Implemented
- **Mode**: Dedicated "Change Detection" request type.
- **Workflow**: 
  - Uses a hardcoded `change_detector` pipeline.
  - Cleans HTML to remove noise (scripts, styles, etc.).
  - Compares current hash with the last successful baseline.
  - Creates a "Website Content Changed" entry in the Feed upon change detection.

#### HTML Fetching ✅ Implemented
- **Service**: WebScrapingService.FetchHtmlAsync()
- Uses `IHttpClientFactory` (named client "scraper")
- 30-second timeout
- Throws on non-success HTTP status codes

#### Rule Application ✅ Implemented
- **Service**: WebScrapingService.ApplyRulesAsync()
- Uses HtmlAgilityPack and Fizzler for CSS selector execution
- Supports tool-based pipelines including `css_selector` and `change_detector`
- Produces structured extraction results and content hashes

#### Supported Extraction Methods & Parsing
- **CSS Selectors**
- **Change detection / content hashing**
- **Line-by-line Diff Generator**: For change detection requests, subsequent changes generate a line-by-line comparison of differences (Before/After) against the previous content run.
- **HTML Content Block Parsing**: Parses raw HTML strings into platform-agnostic, structured content blocks via `HtmlViewBuilderService`.
- **Field extraction**
- **Attribute extraction**
- **Text cleanup**

### 4. Results Feed ✅ Implemented

#### Feed Display
- **Screen**: FeedPage.xaml
- **ViewModel**: FeedViewModel.cs
- **Shows**:
  - Chronologically sorted results (newest first)
  - Filters out duplicates (`!IsDuplicate`)
  - AI, CHANGE, or BASE badges via ResultTypeToBadgeConverter
  - Source info, extracted content, timestamp

#### Feed Actions ✅ Implemented
- Toggle favorite
- Mark as read
- Navigate to ResultDetailsPage on tap

#### Result Details ✅ Implemented
- **Screen**: ResultDetailsPage.xaml
- **ViewModel**: ResultDetailsViewModel.cs
- **Shows**:
  - Full result content and metadata
  - **Structured Dynamic Content**: Rich-text HTML content parsed into blocks and dynamically rendered as native MAUI views (labels, bold/italic/hyperlink spans, frames, and dividers) using `IHtmlViewBuilderService`.
  - Source info and extracted link
  - Status indicators and confidence score
  - Related results
- **Actions**:
  - Toggle favorite
  - Open source URL
  - Open original link

### 5. Scheduling & Automation ✅ Implemented

#### Schedule Types
- **Schedule field**: Stored as string on ExtractionRequest (`hourly`, `daily`, `weekly`)
- **Scheduler**: `SchedulingService` checks due requests every 15 minutes
- **Behavior**: Active requests are auto-run when due

### 6. Secure Settings ✅ Implemented

- **Screen**: SettingsPage.xaml
- **ViewModel**: SettingsViewModel.cs
- **Functionality**:
  - Store Gemini API key in MAUI SecureStorage
  - Clear and save the API key
  - Protect sensitive credentials from source control

### 7. Data Persistence ✅ Implemented

- **ExtractionRequest**: User request configuration
- **ExtractionResult**: Extracted content results (AI_EXTRACTED, CHANGE_DETECTED, BASELINE)
- **ExtractionWorkflow**: Gemini-generated extraction rules
- **ExecutionLog**: Extraction history and metrics
- **Auto-Migration**: Database schema self-upgrades on startup

### 8. Notifications 📋 Not Implemented

#### Planned
- New result notifications
- Failure alerts
- Workflow update notifications

### 9. History & Analytics 🔨 Partial

#### Execution History ✅ Implemented
- View execution history for each request
- See status, timestamps, result counts, and errors

#### Dashboard Analytics 📋 Partial
- HomePage shows static placeholder statistics
- Real dashboard metrics remain to be wired

## UI Screens Overview

| # | Screen | File | ViewModel | Status |
|---|--------|------|-----------|--------|
| 1 | Dashboard | HomePage.xaml | (static) | ✅ |
| 2 | Feed | FeedPage.xaml | FeedViewModel | ✅ |
| 3 | Requests | RequestsListPage.xaml | RequestsViewModel | ✅ |
| 4 | Add Request | AddSourcePage.xaml | AddRequestViewModel | ✅ |
| 5 | Request Details | RequestDetailsPage.xaml | RequestDetailsViewModel | ✅ |
| 6 | Result Details | ResultDetailsPage.xaml | ResultDetailsViewModel | ✅ |
| 7 | Settings | SettingsPage.xaml | SettingsViewModel | ✅ |

## Future Features (Phase 3+)

### Phase 3 (Next)
- [ ] Add search/filter to feed and requests
- [ ] Add notifications and alerts
- [ ] Export results (CSV/JSON)
- [ ] Populate HomePage dashboard with database metrics
- [ ] Polish extraction error recovery UX

### Phase 4
- [ ] Advanced scheduling (custom cron support)
- [ ] Analytics dashboard
- [ ] Cloud backup and sync
- [ ] Workflow templates and sharing
