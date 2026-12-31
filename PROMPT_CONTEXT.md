# Web2Feed (AiApiApp)

A .NET MAUI application that transforms any website into a personalized, structured API and newsfeed using Gemini AI.

## The Vision
The user provides a URL and a natural language description of what they want to track (e.g., "Show me new blog posts about AI" or "Check if the doctor is on holiday"). The app uses AI to understand the website's structure and "compiles" a set of extraction tools. These tools are then executed locally and periodically to populate a personalized newsfeed.

## Core Mechanics
1. **Natural Language Specification**: Users define their data needs in plain English.
2. **AI-Driven Tooling**: Gemini analyzes the site and returns a sequence of extraction rules (CSS selectors, XPath, etc.) that the app can execute.
3. **Local Automation**: Once the extraction logic is established, the app runs it independently on custom intervals.
4. **Self-Healing Logic**: If a website's structure changes and the extraction fails, the app automatically sends the original goal, the previous logic, and the error back to Gemini to recover.
5. **Feed-Centric UI**: Extracted data is presented in a scrollable feed similar to social media platforms.

## Tech Stack
- **Framework**: .NET MAUI (.NET 8) — C# + XAML
- **Database**: SQLite via sqlite-net-pcl
- **AI**: Google Gemini API (REST, direct HTTP)
- **Pattern**: MVVM with Repository pattern and DI

## Current State
- ✅ All 7 UI screens implemented (HomePage, FeedPage, RequestsListPage, AddSourcePage, RequestDetailsPage, ResultDetailsPage, SettingsPage)
- ✅ MVVM layer complete (BaseViewModel + 6 domain ViewModels)
- ✅ SQLite database with AppDatabase, 4 repositories, and DatabaseService facade
- ✅ Gemini API integration (GeminiService + GeminiIntegrationService with prompt templates)
- ✅ ExtractionService orchestrator wired to DI
- ✅ WebScrapingService HTML fetching and rule application implemented
- ✅ `HtmlBlocks` and `HtmlViewBuilderService` implemented to parse extracted HTML into structured blocks and dynamically render native MAUI controls in the result details screen
- ✅ Line-by-line before/after difference diff generator for change detection
- ✅ Shell navigation with Flyout menu and registered routes
- ✅ SchedulingService implemented and started at app startup
- ✅ Settings page and MAUI SecureStorage for API key management

## Notes
- `SchedulingService` checks due requests every 15 minutes for hourly/daily/weekly schedules.
- `WebScrapingService.ApplyRulesAsync()` executes result extraction using HtmlAgilityPack and Fizzler.
- `HtmlViewBuilderService` parses HTML content into structured blocks (e.g. bold/italic/link segments, lists, headers, images) and renders them dynamically as native MAUI controls inside `ResultDetailsPage`.
- `GeminiService` retrieves the API key from SecureStorage rather than hardcoding it.
- HomePage metrics are still placeholder UI and can be wired to live data.
