# Architecture - Web2Feed

The application follows a modular architecture designed to handle dynamic web extraction and AI-driven automation.

## Key Components

### 1. Extraction Engine (Core Logic)
- **Toolbox**: A set of predefined C# functions that can interact with web content (e.g., `GetElementBySelector`, `RegexMatch`, `NavigateToUrl`).
- **Orchestrator**: Executes a sequence of Tool Calls.
- **Scheduler**: Manages background tasks to run extraction sequences at user-defined intervals.

### 2. AI Integration Layer
- **Logic Generator**: Sends the User Goal + URL to Gemini to receive a JSON-based execution plan (the "Tools" to use).
- **Healer**: Triggered on extraction failure; provides context to Gemini to update the execution plan.

### 3. Data Model
- **Source**: Metadata about the website being tracked (URL, Interval, Last Run).
- **ExtractionPlan**: The sequence of tools and parameters provided by AI.
- **FeedItem**: The structured result of an extraction (Title, Content, Date, Link, SourceImage).

### 4. UI Layer (.NET MAUI)
- **MainFeedView**: A scrollable list of `FeedItem` cards with high-quality aesthetics.
- **AddSourceView**: A wizard-style interface for adding a new website and goal.
- **SourceSettingsView**: Manage intervals and view extraction logs.

## Tech Stack
- **Framework**: .NET MAUI (C# / XAML)
- **AI**: Google Gemini API
- **Local Storage**: SQLite (for plans and feed items)
- **HTTP/Web**: `HttpClient` and potentially a headless browser/parser for complex sites.

## Extraction Flow
1. **Initial Phase**: `User Request` -> `Gemini` -> `ExtractionPlan` (JSON).
2. **Execution Phase**: `App` -> `Run(ExtractionPlan)` -> `FeedItem`.
3. **Healing Phase**: `Exception` -> `App + Gemini` -> `New ExtractionPlan`.
