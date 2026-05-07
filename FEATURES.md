# Features Specification

## Core Features

### 1. Request Management

#### Add New Request
- **Screen**: Add Request Screen
- **User Input**:
  - Website URL
  - Natural language description of what to extract
  - Schedule preferences (one-time, daily, hourly, weekly, custom)
  - Optional: filters or specific pages to monitor
- **Output**:
  - Save request configuration
  - Trigger initial extraction

#### View Requests
- **Screen**: Requests List Screen
- **Shows**:
  - List of all active extraction requests
  - Status (active, paused, last run, next run)
  - Website and user's description
  - Number of items extracted
- **Actions**:
  - Pause/Resume
  - Edit request
  - Delete request
  - Manual trigger extraction
  - View extraction history

### 2. Gemini Integration

#### AI-Powered Extraction Rule Generation
- **Input**: Website HTML + User description
- **Output**: JSON extraction configuration containing:
  ```json
  {
    "extraction_steps": [
      {
        "type": "css_selector",
        "selector": ".news-item",
        "fields": {
          "title": "h3.title",
          "date": "span.date",
          "content": "div.content",
          "link": "a.link"
        }
      }
    ],
    "formatting_rules": [...],
    "validation": [...]
  }
  ```

#### Error Recovery
- When extraction fails:
  - Send original request + error details to Gemini
  - Ask for updated extraction rules
  - App attempts re-extraction
  - Log outcome

### 3. Content Extraction Engine

#### Supported Extraction Methods
- **CSS Selectors**: Target HTML elements by class, ID, attributes
- **XPath**: Complex element selection
- **Text Patterns**: Regex-based extraction
- **Attribute Extraction**: Extract href, src, data attributes
- **Text Cleanup**: Remove whitespace, normalize formatting

#### Extraction Operations
- Fetch website content
- Apply extraction rules from Gemini
- Parse and format extracted data
- Handle missing/optional fields
- Generate extraction results

### 4. Results Feed

#### Feed Display
- **Screen**: Results Feed Screen (main user interface)
- **Shows**:
  - Chronologically sorted results from all requests
  - Card-based layout (Instagram/Facebook style)
  - For each result:
    - Source website/request name
    - Extracted content (title, description, data)
    - Timestamp of extraction
    - Link back to original source
    - Whether it's new or previously seen

#### Feed Actions
- Scroll through results
- Open original link in browser
- Mark as read/unread
- Save to favorites
- Share result
- Filter by request source
- Search results

### 5. Scheduling & Automation

#### Schedule Types
- **One-time**: Execute once immediately
- **Hourly**: Every hour
- **Daily**: At specified time each day
- **Weekly**: On selected days at specified time
- **Custom**: Advanced cron syntax support

#### Job Execution
- Background job running via WorkManager
- Battery and network aware
- Exponential backoff on failures
- Notification on new results (optional)

### 6. Data Persistence

#### Local Storage (Room Database)
- **ExtractionRequest**: Configuration for each user request
- **ExtractionResult**: Results from each execution
- **ExtractionWorkflow**: Gemini-generated extraction rules
- **ExecutionLog**: History of extraction attempts

#### Data Schema
- Track creation date, last modified, last executed
- Store website content snapshot for debugging
- Keep extraction errors for recovery analysis
- Version control for workflow changes

### 7. Notifications

#### Notification Types
- **New Results**: When extraction finds new content
- **Extraction Failed**: When automated extraction fails
- **Extraction Updated**: When Gemini updates extraction rules
- **Scheduled Reminder**: Upcoming scheduled extractions

### 8. History & Analytics

#### Extraction History
- View all past extractions for a request
- See what was extracted at each time
- Compare changes between extractions
- Identify trends or patterns

#### Statistics
- Total requests created
- Total content extracted
- Success rate of extractions
- Most frequently updated sources

## UI Screens Overview

### 1. Home Screen
- Welcome message
- Quick stats (total requests, total results, last extraction)
- Quick action button to create new request
- Link to requests and feed

### 2. Add/Edit Request Screen
- Website URL input field
- Description text area
- Schedule selector
- Preview (optional): Show what the website looks like
- Save button

### 3. Requests List Screen
- Scrollable list of all requests
- Each item shows: website, description, status, last run, next run
- Action buttons: pause, edit, delete, manual trigger
- Add new request button

### 4. Results Feed Screen
- Main user interface
- Scrollable feed of all results
- Filter/search options
- Each card shows:
  - Request name/website
  - Extracted content
  - Timestamp
  - Link to original
  - Mark read/favorite buttons

### 5. Request Details Screen
- Full details of a request
- Current extraction rules (from Gemini)
- Execution history
- Last extracted results
- Edit/delete/pause options
- Manual trigger button

### 6. Result Details Screen
- Full details of a single extracted result
- Original website link
- Raw extracted data
- Formatted presentation
- Comparison with previous result (if available)

## Future Features (Phase 2+)

### Phase 2
- [ ] Advanced filtering in feed
- [ ] Saved searches
- [ ] Custom result formatting
- [ ] Email notifications
- [ ] Push notifications

### Phase 3
- [ ] Export results (CSV, JSON, PDF)
- [ ] API endpoint for extracted data
- [ ] Workflow templates/sharing
- [ ] Analytics dashboard

### Phase 4
- [ ] iOS support (MAUI)
- [ ] Web dashboard
- [ ] Multiple user accounts
- [ ] Cloud backup/sync
- [ ] Advanced scheduling (cron, custom intervals)
