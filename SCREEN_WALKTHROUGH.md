# AI Content Extractor — Screen Walkthrough

> **Implementation Status**: All 7 app screens are implemented with XAML, code-behind, and ViewModels wired via DI.

## App Flow Visualization

```
┌─────────────────────────────────────────────────────────────────┐
│                    APP MAIN FLOW                                 │
└─────────────────────────────────────────────────────────────────┘

    ┌──────────────────────────────────────────────┐
    │   USER LAUNCHES APP                          │
    │   ↓                                           │
    │   DASHBOARD (Home Screen)                     │
    │   • Summary widgets                            │
    │   • Quick actions                              │
    │   • Navigation to feed and requests            │
    │   ↓                                           │
    └──────────────────────────────────────────────┘
               │      │      │
        ┌──────┴──┬───┴──┬───┴─────┐
        │         │      │         │
        ↓         ↓      ↓         ↓
    ┌────┐   ┌────┐ ┌────┐   ┌─────────┐
    │FEED│   │REQS│ │ADD │   │SETTINGS │
    │    │   │    │ │NEW │   │         │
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
| Settings | SettingsPage.xaml | SettingsViewModel | FlyoutItem "settings" |

## Screen Details

### 1️⃣ HOME SCREEN (Dashboard)
**File**: `Views/HomePage.xaml` | **ViewModel**: None (static layout)

- Dashboard is implemented with quick action buttons and summary cards.
- Statistics are currently placeholder values and can be wired to real DB metrics.
- Navigation buttons allow creating a request and opening the feed.

### 2️⃣ FEED SCREEN (Results)
**File**: `Views/FeedPage.xaml` | **ViewModel**: `FeedViewModel`

- Displays extraction results in a scrollable card list.
- Supports favorite and read actions.
- Tapping a result opens `ResultDetailsPage`.

### 3️⃣ REQUESTS LIST SCREEN
**File**: `Views/RequestsListPage.xaml` | **ViewModel**: `RequestsViewModel`

- Shows all extraction requests with status badges.
- Supports toggling active state and deleting requests.
- Navigates to request details and new request creation.

### 4️⃣ ADD NEW REQUEST SCREEN
**File**: `Views/AddSourcePage.xaml` | **ViewModel**: `AddRequestViewModel`

- Accepts website URL, extraction goal, and schedule.
- Validates the input and saves the request to SQLite.
- Uses `IExtractionService` for test runs and commit flows.

### 5️⃣ REQUEST DETAILS SCREEN
**File**: `Views/RequestDetailsPage.xaml` | **ViewModel**: `RequestDetailsViewModel`

- Displays request settings and execution history.
- Allows editing the request details.
- Supports manual extraction runs via `RunNow`.

### 6️⃣ RESULT DETAILS SCREEN
**File**: `Views/ResultDetailsPage.xaml` | **ViewModel**: `ResultDetailsViewModel`

- Shows full result content, source metadata, and related results.
- **Dynamic HTML Content Rendering**: Renders structural components of the HTML (paragraphs with bold/italic/hyperlink formatting, headers, bullets, numbers, images, dividers) as native MAUI views dynamically loaded on page binding.
- **Change Diffing Display**: Displays line-by-line content comparisons (before/after modifications) for Change Detection results.
- Supports favorite toggle and opening original links.

### 7️⃣ SETTINGS SCREEN
**File**: `Views/SettingsPage.xaml` | **ViewModel**: `SettingsViewModel`

- Manages the Gemini API key using MAUI SecureStorage.
- Provides secure save and clear actions for the API key.

## Notes

- A Settings screen is available in the Flyout menu.
- Background scheduling is enabled via `SchedulingService`.
- The legacy `MainPage.xaml` remains in the project but is unused.
