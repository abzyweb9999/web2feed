# AI Content Extractor — Screen Walkthrough

> **Implementation Status**: All 6 screens below are fully implemented as XAML views with code-behind and ViewModels wired via DI.

## App Flow Visualization

```
┌─────────────────────────────────────────────────────────────────┐
│                    APP MAIN FLOW                                 │
└─────────────────────────────────────────────────────────────────┘

    ┌──────────────────────────────────────────────┐
    │   USER LAUNCHES APP                          │
    │   ↓                                           │
    │   DASHBOARD (Home Screen)                     │
    │   • Total Requests: 5                         │
    │   • Active Requests: 3                        │
    │   • Total Results: 47                         │
    │   • Success Rate: 95%                         │
    │   • Recent Activity: [list]                   │
    │   ↓                                           │
    └──────────────────────────────────────────────┘
               │      │      │
        ┌──────┴──┬───┴──┬───┴─────┐
        │         │      │         │
        ↓         ↓      ↓         ↓
    ┌────┐   ┌────┐ ┌────┐   ┌─────────┐
    │FEED│   │REQS│ │ADD │   │MANAGE   │
    │    │   │    │ │NEW │   │REQUEST  │
    └────┘   └────┘ └────┘   └─────────┘
        │         │      │
        │         │      └─→ REQUEST DETAILS
        │         │            • Edit URL
        │         │            • Edit Goal
        │         │            • View History
        │         │            • Manual Trigger
        │         │
        │         └─→ REQUEST LIST
        │              • Swipe to Edit
        │              • Swipe to Delete
        │              • Status Badges
        │              • Results Count
        │
        └─→ RESULTS FEED
             • Card-based results
             • Source indicator
             • Extraction time
             • Favorite/read actions
             ↓
             Click Card
             ↓
             RESULT DETAILS
             • Full content
             • Metadata + confidence
             • Related results
             • Share/Favorite/Open actions
```

## Actual Implementation

| Screen | XAML File | ViewModel | Navigation |
|--------|-----------|-----------|------------|
| Dashboard | HomePage.xaml | (static) | FlyoutItem "home" |
| Feed | FeedPage.xaml | FeedViewModel | FlyoutItem "feed" |
| Requests | RequestsListPage.xaml | RequestsViewModel | FlyoutItem "requests" |
| Add Request | AddSourcePage.xaml | AddRequestViewModel | Registered route |
| Request Details | RequestDetailsPage.xaml | RequestDetailsViewModel | Registered route |
| Result Details | ResultDetailsPage.xaml | ResultDetailsViewModel | Registered route |

## Screen Details

### 1️⃣ HOME SCREEN (Dashboard)
**File**: `Views/HomePage.xaml` | **ViewModel**: None (static layout)
```
╔════════════════════════════════════════════════╗
║ Welcome back!                                   ║
║ Here's your extraction activity                ║
╠════════════════════════════════════════════════╣
║                                                ║
║ ┌──────────────────┬──────────────────┐       ║
║ │  Total Requests  │  Active          │       ║
║ │        5         │      3           │       ║
║ │  tracking sites  │  running now     │       ║
║ └──────────────────┴──────────────────┘       ║
║                                                ║
║ ┌──────────────────┬──────────────────┐       ║
║ │Results Extracted │  Success Rate    │       ║
║ │       47         │     95.0%        │       ║
║ │  from all reqs   │   extraction     │       ║
║ └──────────────────┴──────────────────┘       ║
║                                                ║
║ QUICK ACTIONS                                  ║
║ [Create New Request]                           ║
║ [View All Results]                             ║
║                                                ║
║ RECENT ACTIVITY                                ║
║ 🟢 Website AI News added 2 results             ║
║ 🔵 Tech Updates extracted 1 result             ║
║ ⚪ Doctor's Clinic no new updates              ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Note**: Statistics are currently static placeholder values. Need to wire to database queries.

### 2️⃣ FEED SCREEN (Results)
**File**: `Views/FeedPage.xaml` | **ViewModel**: `FeedViewModel`
```
╔════════════════════════════════════════════════╗
║ Your Feed                                       ║
║ AI-extracted updates from your web sources     ║
╠════════════════════════════════════════════════╣
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ ▓ AI News • 5 mins ago                │    ║
║ │                                        │    ║
║ │ New AI Model Released in 2024         │    ║
║ │                                        │    ║
║ │ Google announces new GenerativeAI     │    ║
║ │ model with improved performance and   │    ║
║ │ lower latency...                      │    ║
║ │                                        │    ║
║ │ View Source      [Share]               │    ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ ● Tech Updates • 1 hour ago            │    ║
║ │                                        │    ║
║ │ React 19 Now Available                 │    ║
║ │                                        │    ║
║ │ The React team released version 19     │    ║
║ │ with new hooks and improved tree       │    ║
║ │ structure...                           │    ║
║ │                                        │    ║
║ │ View Source      [Share]               │    ║
║ └────────────────────────────────────────┘    ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Bindings**: Results → ObservableCollection<ExtractionResult>, ToggleFavorite, MarkRead commands

### 3️⃣ REQUESTS LIST SCREEN
**File**: `Views/RequestsListPage.xaml` | **ViewModel**: `RequestsViewModel`
```
╔════════════════════════════════════════════════╗
║ Extraction Requests                            ║
║ Manage your web monitoring tasks               ║
╠════════════════════════════════════════════════╣
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ https://news.ai.com             [ACTIVE]   ║
║ │                                        │    ║
║ │ I want new news entries with dates     │    ║
║ │                                        │    ║
║ │ Schedule: Every 1 hour                │    ║
║ │ Last run: 2 mins ago          5 results     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ https://dev.blog.com           [ACTIVE]   ║
║ │                                        │    ║
║ │ I want updates on new technologies     │    ║
║ │                                        │    ║
║ │ Schedule: Daily                        │    ║
║ │ Last run: 3 hours ago         2 results     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ https://clinic.com             [PAUSED]   ║
║ │                                        │    ║
║ │ Monitor holiday closures               │    ║
║ │                                        │    ║
║ │ Schedule: Weekly                       │    ║
║ │ Last run: 5 days ago          0 results     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ [+]      Create New Request            │    ║
║ └────────────────────────────────────────┘    ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Bindings**: Requests → ObservableCollection<ExtractionRequest>, DeleteRequest, ToggleActive commands  
**Converters**: BoolToActiveColorConverter, BoolToActiveStatusConverter

### 4️⃣ ADD NEW REQUEST SCREEN
**File**: `Views/AddSourcePage.xaml` | **ViewModel**: `AddRequestViewModel`
```
╔════════════════════════════════════════════════╗
║ Connect to the Web                             ║
║ Tell AI what to watch for on any website       ║
╠════════════════════════════════════════════════╣
║                                                ║
║ WEBSITE URL                                    ║
║ ┌──────────────────────────────────────┐     ║
║ │ https://example.com/news             │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ YOUR GOAL                                      ║
║ ┌──────────────────────────────────────┐     ║
║ │ I want to know about new news        │     ║
║ │ entries with a title and date...     │     ║
║ │                                      │     ║
║ │ Tip: Be specific about what info     │     ║
║ │      you want to extract.            │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ CHECK INTERVAL                                 ║
║ ┌──────┐┌──────┐┌──────┐┌──────┐            ║
║ │Every ││Every ││      ││      │            ║
║ │  1   ││  6   ││Daily ││Weekly│            ║
║ │hour  ││hours ││      ││      │            ║
║ │ [✓] ││      ││      ││      │            ║
║ └──────┘└──────┘└──────┘└──────┘            ║
║                                                ║
║ [Generate Extraction Plan]                     ║
║                                                ║
║ Gemini will analyze the site to build          ║
║ your custom API.                               ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Bindings**: WebsiteUrl, Description, Schedule, Notes, SaveCommand (with CanExecute validation)  
**Validation**: URL must be http/https, URL and description must be non-empty

### 5️⃣ REQUEST DETAILS SCREEN
**File**: `Views/RequestDetailsPage.xaml` | **ViewModel**: `RequestDetailsViewModel`
```
╔════════════════════════════════════════════════╗
║ Request Details                                ║
╠════════════════════════════════════════════════╣
║                                                ║
║ WEBSITE URL                                    ║
║ ┌──────────────────────────────────────┐     ║
║ │ https://news.ai.com                  │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ YOUR GOAL                                      ║
║ ┌──────────────────────────────────────┐     ║
║ │ I want new news entries with dates   │     ║
║ │ and titles                           │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ SCHEDULE                                       ║
║ [Every 1 hour ↓]                              ║
║                                                ║
║ STATUS                                         ║
║ ┌──────────────────────────────────────┐     ║
║ │ 🟢 Active | Last run: 2 mins ago     │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ EXTRACTION RULES                               ║
║ ┌──────────────────────────────────────┐     ║
║ │ Version 1                            │     ║
║ │ Updated: 5/7/2026 8:30 PM           │     ║
║ │ AI-generated extraction rules are    │     ║
║ │ automatically applied                │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ Total Results Extracted   │        5          ║
║ ────────────────────────────────────────     ║
║                                                ║
║ RECENT EXECUTIONS                              ║
║ ⚫ 5/7/2026 8:32 PM | SUCCESS | 1 item        ║
║ ⚫ 5/7/2026 7:32 PM | SUCCESS | 0 items       ║
║ ⚫ 5/7/2026 6:32 PM | SUCCESS | 2 items       ║
║                                                ║
║ [Save Changes]                                 ║
║ [Run Extraction Now]                           ║
║ [Delete Request]                               ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Bindings**: Request properties, Results collection, ExecutionHistory, ResultsCount, Status, StatusColor, LastRunRelative  
**Converters**: StatusToColorConverter for execution history items

### 6️⃣ RESULT DETAILS SCREEN
**File**: `Views/ResultDetailsPage.xaml` | **ViewModel**: `ResultDetailsViewModel`
```
╔════════════════════════════════════════════════╗
║ Result Details                                 ║
╠════════════════════════════════════════════════╣
║                                                ║
║ ▓ AI News | Extracted: 5/7/2026 10:45 PM    ║
║                                                ║
║ TITLE                                          ║
║ New Generative AI Model Released               ║
║                                                ║
║ DESCRIPTION                                    ║
║ ┌──────────────────────────────────────┐     ║
║ │ Google announces new GenerativeAI    │     ║
║ │ model with improved performance and  │     ║
║ │ lower latency, making it more        │     ║
║ │ efficient for production use...      │     ║
║ └──────────────────────────────────────┘     ║
║                                                ║
║ ADDITIONAL FIELDS                              ║
║ (dynamic — CONTENT, LINK, TAGS, NOTES)         ║
║                                                ║
║ METADATA                                       ║
║ Extracted: 5/7/2026 10:45 PM | Status: New   ║
║ Confidence: 95% | NEW                         ║
║                                                ║
║ https://news.ai.com/article123 [→ Open]      ║
║                                                ║
║ [Share Result]                                 ║
║ [Save to Favorites]                            ║
║ [Open Original]                                ║
║                                                ║
║ RELATED RESULTS                                ║
║ • AI Model Benchmarks Published                ║
║ • New Features Explained                       ║
║                                                ║
╚════════════════════════════════════════════════╝
```
**Bindings**: ResultTitle, Description, ExtractedAt, Status, StatusColor, ConfidenceScore, ConfidenceColor, SourceName, SourceColor, AdditionalFields, RelatedResults  
**Actions**: ToggleFavorite, OpenSource, OpenOriginal, RelatedResultSelected (navigates to another ResultDetailsPage)

## Color Legend

```
🔘 Status Indicators:
   🟢 Active/Success  (#4CAF50)
   🔵 Neutral/Info
   🟡 Warning/Attention  (#FF9800)
   🔴 Error/Failed  (#F44336)
   ⚫ Completed/History
   ⚪ Pending/Inactive  (#9E9E9E)
```

## Navigation Shortcuts

```
From Dashboard:
  • Tap "Create New Request" → AddSourcePage (///AddSourcePage)
  • Tap "View All Results" → FeedPage (///feed)
  • Tap "Requests" (flyout) → RequestsListPage

From Feed:
  • Tap result card → ResultDetailsPage?resultId={id}

From Requests List:
  • Tap request card → RequestDetailsPage?requestId={id}
  • Tap "+" button → AddSourcePage

From Request Details:
  • Tap "Save Changes" → Save & stay
  • Tap "Run Extraction" → (not yet wired)
  • Tap "Delete" → Delete & navigate back

From Result Details:
  • Tap "Favorite" → Toggle favorite
  • Tap "Open" → Open URL in browser
  • Tap related result → Navigate to ResultDetailsPage
```

---

**UI/UX Design Notes:**
- All screens use a dark theme with dark blue/near-black backgrounds
- Card-based layouts with rounded corners and elevated surfaces
- Clear visual hierarchy with typography and spacing
- Status color coding via value converters (BoolToActiveColor, StatusToColor)
- Accessible touch targets
- Responsive design via MAUI layout system
