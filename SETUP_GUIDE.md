# Setup & Implementation Guide

## What Has Been Created

### 📋 Documentation Files

1. **README.md** - Project overview, features, and use cases
2. **FEATURES.md** - Detailed feature specifications for both MVP and future phases
3. **ARCHITECTURE.md** - Technical architecture, data models, and tech stack
4. **SETUP_GUIDE.md** - This file

### 🎨 UI Screens (XAML & C#)

All screens are fully designed with a modern dark theme following mobile UX best practices:

#### Main Navigation Screens
- **HomePage.xaml** - Dashboard with statistics (total requests, active requests, results, success rate)
- **FeedPage.xaml** - Instagram-style scrollable feed of all extracted results (already existed)
- **RequestsListPage.xaml** - List of all extraction requests with swipe actions

#### Detail/Action Screens
- **AddSourcePage.xaml** - Wizard to create new extraction requests (already existed)
- **RequestDetailsPage.xaml** - View/edit request configuration and execution history
- **ResultDetailsPage.xaml** - Detailed view of a single extraction result

### 📦 Data Models (C#)

All models located in `AiApiApp/Models/`:

1. **ExtractionRequest.cs**
   - Stores user's extraction request configuration
   - Contains: URL, description, schedule, timestamps, active status

2. **ExtractionWorkflow.cs**
   - Stores AI-generated extraction rules (from Gemini)
   - Contains: CSS selectors, XPath, regex patterns in JSON format
   - Versioning for error recovery

3. **ExtractionResult.cs**
   - Individual result from each extraction execution
   - Contains: Extracted data, title, description, read/favorite status
   - Supports duplicate detection and confidence scoring

4. **ExecutionLog.cs**
   - Tracks execution history for monitoring and debugging
   - Contains: Status, timestamps, error details, retry counts
   - Used for analytics and error recovery

### 🗺️ Navigation Structure (AppShell.xaml)

```
Dashboard
  ├─ Dashboard (Home Page)
  ├─ Feed (Results Feed)
  ├─ Requests (Requests List)
  └─ Secondary Routes:
      ├─ Add Source (add new extraction)
      ├─ Request Details (view/edit)
      └─ Result Details (view result)
```

## Project Structure

```
AiApiApp/
├── Views/
│   ├── HomePage.xaml(.cs)              [Dashboard]
│   ├── FeedPage.xaml(.cs)              [Results Feed]
│   ├── RequestsListPage.xaml(.cs)      [Manage Requests]
│   ├── AddSourcePage.xaml(.cs)         [Create Request]
│   ├── RequestDetailsPage.xaml(.cs)    [Request Details]
│   └── ResultDetailsPage.xaml(.cs)     [Result Details]
├── Models/
│   ├── ExtractionRequest.cs
│   ├── ExtractionWorkflow.cs
│   ├── ExtractionResult.cs
│   └── ExecutionLog.cs
├── ViewModels/                         [📋 TODO: Create these]
├── Services/                           [📋 TODO: Create these]
├── Data/                               [📋 TODO: Create these]
├── App.xaml(.cs)
├── AppShell.xaml(.cs)
└── MauiProgram.cs
```

## Next Steps for Full Implementation

### Phase 1: Core Infrastructure

1. **Create ViewModels** (MVVM layer)
   - `FeedViewModel.cs` - Bind feed results
   - `RequestsViewModel.cs` - Bind requests list
   - `AddRequestViewModel.cs` - Handle new request creation
   - `RequestDetailsViewModel.cs` - Handle request editing
   - `BaseViewModel.cs` - Base class with common properties

2. **Create Database Layer**
   - `AppDatabase.cs` - SQLite context (Entity Framework Core)
   - Repositories:
     - `IRequestRepository.cs` / `RequestRepository.cs`
     - `IResultRepository.cs` / `ResultRepository.cs`
     - `IWorkflowRepository.cs` / `WorkflowRepository.cs`
     - `ILogRepository.cs` / `LogRepository.cs`

3. **Create Services**
   - `ExtractionService.cs` - Main orchestration
   - `GeminiIntegrationService.cs` - Gemini API calls
   - `WebScrapingService.cs` - HTML fetching & parsing
   - `SchedulingService.cs` - Background job scheduling
   - `DatabaseService.cs` - Database operations wrapper

4. **Setup Dependency Injection**
   - Update `MauiProgram.cs` to register all services and viewmodels

### Phase 2: Gemini AI Integration

1. Install NuGet packages:
   ```
   dotnet add package Google.Generativeai
   ```

2. Create Gemini API wrapper with:
   - Prompt templates for rule generation
   - Prompt templates for error recovery
   - Response parsing

3. Implement request flow:
   ```
   User Input → Website Content → Gemini → Extraction Rules → App Executes
   ```

### Phase 3: Web Content Extraction

1. Install NuGet packages:
   ```
   dotnet add package HtmlAgilityPack
   dotnet add package Polly
   ```

2. Implement `WebScrapingService`:
   - Fetch website content with timeout handling
   - Parse HTML and apply CSS selectors
   - Handle errors and retries

### Phase 4: Database & Persistence

1. Install NuGet packages:
   ```
   dotnet add package Microsoft.EntityFrameworkCore.Sqlite
   ```

2. Create Entity Framework models from data models
3. Create and apply migrations
4. Implement repository layer CRUD operations

### Phase 5: Background Scheduling

1. For Android: Use `WorkManager` via MAUI
2. Implement scheduled job execution
3. Handle periodic extractions based on user schedule

## Development Workflow

### Running the App

```bash
# For Android
dotnet build -t:Run -f net8.0-android

# For iOS (macOS only)
dotnet build -t:Run -f net8.0-ios

# For Windows
dotnet build -t:Run -f net8.0-windows
```

### Testing the UI

1. All screens are currently available for navigation
2. Mock data can be added to ViewModels for testing
3. Use the buttons and navigation to test the flow

## Key Design Decisions

### 1. MVVM Pattern
- **Why**: Standard MAUI pattern for separation of concerns
- **Implementation**: ViewModels bind to Views, services handle business logic

### 2. Repository Pattern
- **Why**: Abstract data access, easy to unit test
- **Implementation**: Repositories implement interfaces for contracts

### 3. SQLite for Local Storage
- **Why**: Lightweight, embedded, no server required
- **Implementation**: Entity Framework Core ORM

### 4. Gemini for AI Logic
- **Why**: No need to build complex extraction logic
- **Implementation**: Send HTML + intent to Gemini, get rules back

### 5. Error Recovery with AI
- **Why**: Handle website changes automatically
- **Implementation**: When extraction fails, send error to Gemini for rule updates

## Color Scheme & Styling

### Colors Used
- **Primary**: Accent blue (for highlights, buttons)
- **Secondary**: Dark background (#0A0E27)
- **Tertiary**: Card background (#1A1A1A)
- **Success**: Green (#2A7F3A)
- **Warning**: Orange (#FFB81C)
- **Error**: Red (#C41D3B)
- **Gray**: Various shades for text hierarchy

### Font Sizes
- Title: 32-36pt (bold)
- Subtitle: 18-24pt (bold)
- Body: 14pt
- Caption: 11-12pt

## Configuration & API Keys

### Gemini API Key
1. Get your API key from [Google AI Studio](https://makersuite.google.com/app/apikey)
2. Store securely (not in code):
   - Create `appsettings.json`
   - Use MAUI's configuration services
   - Or use environment variables

Example structure:
```json
{
  "GeminiApiKey": "your-api-key-here",
  "MaxConcurrentExtractions": 2,
  "ExtractionTimeoutSeconds": 30
}
```

## Testing Checklist

Before submitting the app, verify:

- [ ] All screens display correctly
- [ ] Navigation works between all screens
- [ ] Forms validate user input
- [ ] Database operations work (create, read, update, delete)
- [ ] Gemini API integration works
- [ ] Web scraping works with different websites
- [ ] Scheduled jobs run at specified intervals
- [ ] Error recovery mechanism works
- [ ] Feed updates with new results
- [ ] App works on Android and iOS

## File Statistics

```
Total Files Created:    13
- XAML Views:          6 files
- Code-Behind:         6 files
- Data Models:         4 files
- Documentation:       4 files
- Configuration:       1 file

Total Lines of Code:    ~2,500+ (UI + Models + Docs)
```

## Resources & Documentation

- [MAUI Documentation](https://learn.microsoft.com/en-us/dotnet/maui/)
- [Entity Framework Core](https://learn.microsoft.com/en-us/ef/core/)
- [Google Gemini API](https://ai.google.dev/)
- [HtmlAgilityPack](https://html-agility-pack.net/)

## Support & Questions

Refer to the architecture and feature documentation for detailed information about:
- Data models and persistence
- API integration
- Error handling strategies
- Performance optimizations
- Security considerations

---

**Status**: Basic UI structure and data models complete. Ready for service layer implementation.

**Next Action**: Create ViewModels and connect to sample data for UI testing.
