# Web2Feed (AiApiApp)

A .NET MAUI application that transforms any website into a personalized, structured API and newsfeed using Gemini AI.

## The Vision
The user provides a URL and a natural language description of what they want to track (e.g., "Show me new blog posts about AI" or "Check if the doctor is on holiday"). The app uses AI to understand the website's structure and "compiles" a set of extraction tools. These tools are then executed locally and periodically to populate a personalized newsfeed.

## Core Mechanics
1. **Natural Language Specification**: Users define their data needs in plain English.
2. **AI-Driven Tooling**: Gemini analyzes the site and returns a sequence of extraction rules (CSS selectors, XPath, etc.) that the app can execute.
3. **Local Automation**: Once the extraction logic is established, the app runs it independently on custom intervals, bypassing the need for constant AI intervention.
4. **Self-Healing Logic**: If a website's structure changes and the extraction fails, the app automatically sends the original goal, the previous logic, and the error back to Gemini to "re-heal" the extraction path.
5. **Feed-Centric UI**: All extracted data is presented in a modern, scrollable feed similar to social media platforms.

## Tech Stack
- **Framework**: .NET MAUI (.NET 8) — C# + XAML
- **Database**: SQLite via sqlite-net-pcl
- **AI**: Google Gemini API (REST, direct HTTP)
- **Pattern**: MVVM with Repository pattern and DI

## Current State
- ✅ All 6 UI screens implemented (HomePage, FeedPage, RequestsListPage, AddSourcePage, RequestDetailsPage, ResultDetailsPage)
- ✅ MVVM layer complete (BaseViewModel + 5 domain ViewModels)
- ✅ SQLite database with AppDatabase, 4 repositories, and DatabaseService facade
- ✅ Gemini API integration (GeminiService + GeminiIntegrationService with prompt templates)
- ✅ ExtractionService orchestrator wired to all dependencies
- ✅ WebScrapingService HTML fetching implemented
- ✅ Shell navigation with Flyout menu and route registration
- ✅ Value converters for UI data binding
- 🔨 WebScrapingService rule application (ApplyRules) is a stub — HtmlAgilityPack installed, logic pending
- 🔨 SchedulingService not yet created
- 🔨 ExtractionService/GeminiIntegrationService not yet registered in DI
