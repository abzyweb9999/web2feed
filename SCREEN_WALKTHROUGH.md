# AI Content Extractor - Screen Walkthrough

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
             • Instagram-style cards
             • Source indicator
             • Extraction time
             • View original button
             • Share/Save buttons
             ↓
             Click Card
             ↓
             RESULT DETAILS
             • Full content
             • Metadata
             • Related results
             • Share/Favorite actions
```

## Screen Details

### 1️⃣ HOME SCREEN (Dashboard)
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

### 2️⃣ FEED SCREEN (Results)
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
║ ┌────────────────────────────────────────┐    ║
║ │ [+] Floating button to add new request │    ║
║ └────────────────────────────────────────┘    ║
║                                                ║
╚════════════════════════════════════════════════╝
```

### 3️⃣ REQUESTS LIST SCREEN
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
║ │                              [SWIPE→]    ║
║ │                         [Edit] [Delete]     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ https://dev.blog.com           [ACTIVE]   ║
║ │                                        │    ║
║ │ I want updates on new technologies     │    ║
║ │                                        │    ║
║ │ Schedule: Daily                        │    ║
║ │ Last run: 3 hours ago         2 results     ║
║ │                              [SWIPE→]    ║
║ │                         [Edit] [Delete]     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ https://clinic.com             [PAUSED]   ║
║ │                                        │    ║
║ │ Monitor holiday closures               │    ║
║ │                                        │    ║
║ │ Schedule: Weekly                       │    ║
║ │ Last run: 5 days ago          0 results     ║
║ │                              [SWIPE→]    ║
║ │                      [Resume] [Delete]     ║
║ └────────────────────────────────────────┘    ║
║                                                ║
║ ┌────────────────────────────────────────┐    ║
║ │ [+]      Create New Request            │    ║
║ └────────────────────────────────────────┘    ║
║                                                ║
╚════════════════════════════════════════════════╝
```

### 4️⃣ ADD NEW REQUEST SCREEN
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
║ │  1   ││  6   ││Daily ││Weekly           ║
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

### 5️⃣ REQUEST DETAILS SCREEN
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

### 6️⃣ RESULT DETAILS SCREEN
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
║ AUTHOR                                         ║
║ ┌──────────────────────────────────────┐     ║
║ │ John Smith                           │     ║
║ └──────────────────────────────────────┘     ║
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

## Color Legend

```
🔘 Status Indicators:
   🟢 Active/Success
   🔵 Neutral/Info
   🟡 Warning/Attention
   🔴 Error/Failed
   ⚫ Completed/History
   ⚪ Pending/Inactive
```

## Navigation Shortcuts

```
From Dashboard:
  • Tap "Create New Request" → Add Source Screen
  • Tap "View All Results" → Feed Screen
  • Tap "Requests" (menu) → Requests List

From Feed:
  • Tap result card → Result Details
  • Tap any result → Result Details
  • Tap "+" button → Add Source

From Requests List:
  • Tap request card → Request Details
  • Swipe right → Edit/Delete menu
  • Tap "+" button → Add Source

From Request Details:
  • Tap "Save Changes" → Save & return
  • Tap "Run Extraction" → Start extraction
  • Tap "Delete" → Confirm & return to list

From Result Details:
  • Tap "Share" → Share dialog
  • Tap "Save" → Add to favorites
  • Tap "Open" → Open in browser
  • Tap related result → Navigate to it
```

---

**UI/UX Design Notes:**
- All screens follow Material Design 3 guidelines
- Dark theme optimized for battery usage and nighttime use
- Card-based layouts promote easy scanning
- Clear visual hierarchy with typography and spacing
- Consistent color coding for status and actions
- Accessible touch targets (minimum 48x48 dp)
- Responsive design for various screen sizes
