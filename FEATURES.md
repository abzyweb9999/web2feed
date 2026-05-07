# Features Specification

## Core Features

### 1. Request Management

#### Add New Request ✅ Implemented
- **Screen**: AddSourcePage.xaml
- **ViewModel**: AddRequestViewModel.cs
- **User Input**:
  - Website URL (validated: must be http/https)
  - Natural language description of what to extract
  - Schedule preferences (hourly, daily, weekly, custom)
  - Optional notes
- **Output**:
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
  - Full request configuration (URL, description, schedule)
  - Status with color indicator
  - Results count and success count
  - Execution history (ExecutionLog list)
  - Relative last-run time ("2h ago", "Never run")
- **Actions**:
  - Save changes
  - Delete request
  - Toggle active/paused

### 2. Gemini Integration ✅ Implemented

#### AI-Powered Extraction Rule Generation
- **Service**: GeminiIntegrationService.cs (domain) + GeminiService.cs (transport)
- **Input**: Website HTML (truncated to 20K chars) + User description
- **Output**: ExtractionWorkflow with JSON extraction rules containing:
  ```json
  {
    "extraction_rules": [
      {
        "type": "css_selector",
        "container": "<CSS selector for the repeating item>",
        "fields": {
          "title": "<CSS selector>",
          "description": "<CSS selector>",
          "link": "<CSS selector or attribute>",
          "date": "<CSS selector>",
          "image": "<CSS selector>"
        }
      }
    ],
    "confidence": <integer 0-100>,
    "notes": "<any caveats>"
  }
  ```
- **Model**: Gemini 2.5 Flash via REST API
- **Response Handling**: Strips markdown fences, parses confidence, stores raw AI response

#### Error Recovery (Self-Healing) ✅ Implemented
- **Service**: GeminiIntegrationService.RecoverWorkflowAsync()
- When extraction fails:
  - Send original request + broken rules + error details + fresh HTML to Gemini
  - Gemini returns corrected extraction rules
  - Old workflow deactivated, new version saved
  - Workflow version incremented

### 3. Content Extraction Engine 🔨 Partial

#### HTML Fetching ✅ Implemented
- **Service**: WebScrapingService.FetchHtmlAsync()
- Uses `IHttpClientFactory` (named client "scraper")
- 30-second timeout
- Throws on non-success HTTP status codes

#### Rule Application 📋 Stub
- **Service**: WebScrapingService.ApplyRulesAsync()
- Currently returns empty list
- HtmlAgilityPack installed (1.12.4), parsing logic pending
- Planned: Parse ExtractionWorkflow.ExtractionRules JSON and apply to HTML

#### Supported Extraction Methods (Planned)
- **CSS Selectors**: Target HTML elements by class, ID, attributes
- **XPath**: Complex element selection
- **Text Patterns**: Regex-based extraction
- **Attribute Extraction**: Extract href, src, data attributes
- **Text Cleanup**: Remove whitespace, normalize formatting

### 4. Results Feed ✅ Implemented

#### Feed Display
- **Screen**: FeedPage.xaml
- **ViewModel**: FeedViewModel.cs
- **Shows**:
  - Chronologically sorted results (newest first)
  - Filters out duplicates (`!IsDuplicate`)
  - Card-based layout
  - For each result:
    - Source website info
    - Extracted content (title, description)
    - Timestamp of extraction
    - Action buttons

#### Feed Actions ✅ Implemented
- Toggle favorite
- Mark as read
- Navigate to ResultDetailsPage on tap

#### Result Details ✅ Implemented
- **Screen**: ResultDetailsPage.xaml
- **ViewModel**: ResultDetailsViewModel.cs
- **Shows**:
  - Full result content (title, description, additional fields)
  - Source info (extracted from parent request URL)
  - Status (NEW/READ/UNREAD) with color indicators
  - Confidence score with color coding (green/orange/red)
  - Related results (same request, up to 5, newest first)
  - Dynamic additional fields (content, link, tags, notes)
- **Actions**:
  - Toggle favorite
  - Open source URL in browser
  - Open original link in browser
  - Navigate to related results

### 5. Scheduling & Automation 📋 Not Implemented

#### Schedule Types (Model Support Only)
- **Schedule field**: Stored as string on ExtractionRequest ("hourly", "daily", "weekly", or cron)
- **No runtime scheduler**: SchedulingService does not exist yet

#### Planned
- Background job running via WorkManager (Android)
- Support schedules: hourly, daily, weekly, custom cron
- Trigger ExtractionService at scheduled times
- Respect battery/network constraints

### 6. Data Persistence ✅ Implemented

#### Local Storage (SQLite via sqlite-net-pcl)
- **ExtractionRequest**: Configuration for each user request
- **ExtractionResult**: Results from each execution
- **ExtractionWorkflow**: Gemini-generated extraction rules (versioned)
- **ExecutionLog**: History of extraction attempts with full metrics

#### Database Architecture
- `AppDatabase.cs`: SQLiteAsyncConnection, table creation
- `BaseRepository<T>`: Generic CRUD operations
- 4 concrete repositories with domain-specific queries
- `DatabaseService`: Facade aggregating all repositories
- Database initialized on app startup via `App.xaml.cs`

### 7. Notifications 📋 Not Implemented

#### Planned
- **New Results**: When extraction finds new content
- **Extraction Failed**: When automated extraction fails
- **Extraction Updated**: When Gemini updates extraction rules

### 8. History & Analytics 🔨 Partial

#### Execution History ✅ Implemented
- View all past executions for a request (RequestDetailsPage)
- See status, timestamps, result counts per execution
- Status color coding (SUCCESS=green, FAILED=red, PARTIAL=orange)

#### Statistics 📋 Not Implemented
- HomePage has placeholder stats UI but no real data binding yet

## UI Screens Overview (All Implemented)

| # | Screen | File | ViewModel | Status |
|---|--------|------|-----------|--------|
| 1 | Dashboard | HomePage.xaml | (none — static) | ✅ |
| 2 | Add Request | AddSourcePage.xaml | AddRequestViewModel | ✅ |
| 3 | Requests List | RequestsListPage.xaml | RequestsViewModel | ✅ |
| 4 | Results Feed | FeedPage.xaml | FeedViewModel | ✅ |
| 5 | Request Details | RequestDetailsPage.xaml | RequestDetailsViewModel | ✅ |
| 6 | Result Details | ResultDetailsPage.xaml | ResultDetailsViewModel | ✅ |

## Future Features (Phase 2+)

### Phase 2 (Next)
- [ ] Implement rule application engine (HtmlAgilityPack ✅ installed)
- [ ] SchedulingService for background extraction
- [ ] Register ExtractionService + GeminiServices in DI
- [ ] Wire "Run Extraction Now" button to ExtractionService
- [ ] Real statistics on HomePage

### Phase 3
- [ ] Advanced filtering and search in feed
- [ ] Saved searches
- [ ] Export results (CSV, JSON, PDF)
- [ ] Retry policies with Polly
- [ ] Push notifications

### Phase 4
- [ ] Analytics dashboard
- [ ] Workflow templates/sharing
- [ ] Cloud backup and sync
- [ ] Multiple user accounts
- [ ] Move API key to secure storage
