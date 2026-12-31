# Implementation Plan — Tool-Based Extraction Pipeline

> **Last updated**: May 8, 2026
> **Status**: COMPLETED
> **Goal**: Transform the stub extraction pipeline into a working, tool-based system where Gemini generates chained tool instructions and WebScrapingService executes them.

---

## Current State

| Component | Status | Notes |
|-----------|--------|-------|
| UI (7 screens) | ✅ Done | Dark theme, MVVM wired, Settings page added |
| ViewModels (7) | ✅ Done | All bound to views |
| Data Layer (SQLite) | ✅ Done | 4 repos, facade pattern |
| `GeminiService` | ✅ Done | Registered in DI, using `ILogger` and `SecureStorage` |
| `GeminiIntegrationService` | ✅ Done | Registered in DI, generates tool-based pipelines via Structured Output |
| `ExtractionService` | ✅ Done | Registered in DI, supports `TestRunAsync`, `CommitTestRunAsync`, and improved `RecoverAsync` |
| `WebScrapingService.FetchHtmlAsync` | ✅ Working | HttpClient via IHttpClientFactory |
| `WebScrapingService.ApplyRulesAsync` | ✅ Done | Full tool-based rule engine (`css_selector`, `change_detector`) with granular error reporting |
| Background Scheduling | ✅ Done | `SchedulingService` implemented with background timer |
| API key security | ✅ Done | Moved to `SecureStorage`, configurable via Settings UI |

---

## Phase 1 — Unblock the Pipeline ✅
### 1.1 Register Missing Services in DI ✅
### 1.2 Wire "Test Run" into AddRequestViewModel ✅
### 1.3 Wire "Run Now" on RequestDetailsPage ✅

---

## Phase 2 — Implement the Tool-Based Rule Engine ✅
### 2.1 Define the Tool Pipeline Schema ✅
### 2.2 Create Tool Models ✅
### 2.3 Implement Tool Handlers in WebScrapingService ✅
### 2.4 Update GeminiIntegrationService Prompts ✅

---

## Phase 3 — Test & Verify User Flow ✅
### 3.1 Add TestRunAsync to ExtractionService ✅
### 3.2 Update AddRequestViewModel for Test Flow ✅
### 3.3 Update AddSourcePage UI ✅

---

## Phase 4 — Robustness & Observability ✅
### 4.1 Structured Logging ✅
### 4.2 Capture Tool-Level Errors in ExecutionLog ✅
- [x] Record which tool failed in `ExecutionLog.FailedTool`
- [x] Record step index of failure in `ExecutionLog.FailedStepIndex`
### 4.3 Error Recovery Improvements ✅
- [x] Update `RecoverAsync` to include tool-level failure context in recovery prompt
- [x] Add retry limit (3 attempts)
### 4.4 API Key Security ✅
- [x] Move API key from `GeminiService.cs` to `SecureStorage`
- [x] Add `SettingsPage` and `SettingsViewModel` for key configuration

---

## Phase 5 — Background Scheduling ✅
- [x] Create `ISchedulingService` / `SchedulingService`
- [x] Implement background timer (cross-platform 15m interval)
- [x] Wire to `App.xaml.cs` for startup
- [x] Support `hourly`, `daily`, `weekly` schedules

---

## Phase 6 — Refinement & Next Steps 🏗️

### 6.1 Pipeline Reliability & Prompt Engineering
*Focus: Enhancing the precision of AI-generated pipelines and developer observability.*
- [x] **Structured Output Enhancement**: Update the Gemini prompt and JSON schema to include `Note` and `CanProcess`.
- [x] **Metadata Filtering Heuristics**: Prefer `css_selector` before `change_detector` when possible.
- [x] **Few-Shot Pattern Library**: Add examples for common extraction patterns.
- [x] **Internal Debugging Utility**: Add debug output for test runs in `AddSourcePage`.
- [x] **Server-Side Validation**: Reject pipelines without a grounding `css_selector`.

### 6.2 Intelligent Change Detection & State Seeding
*Focus: Eliminating false positives during initial setup and improving state persistence.*
- [x] **Test Run State Seeding**: Capture the initial baseline hash during test runs.
- [x] **Silent Initialization**: First-run change detector initializes with a BASELINE snapshot.
- [x] **Hash Management**: Persist `LastKnownHash` (ContentHash) in ExecutionLogs between workflow executions.
- [x] **Dedicated Path**: Move change detection out of AI pipeline into a hardcoded dedicated path.

### 6.5 Database Integrity
- [x] **Schema Migrations**: Implement `MigrateSchemaAsync` to handle adding new columns to existing tables automatically.

---

## Phase 7 — Structured HTML Content & Dynamic Rendering ✅

### 7.1 Platform-Agnostic Block Models ✅
- [x] Create base model `HtmlContentBlock` and concrete subclasses (`ParagraphBlock`, `HeaderBlock`, `ListBlock`, `ImageBlock`, `DividerBlock`) to represent parsed HTML structures in a platform-agnostic way.
- [x] Create `TextSegment` to capture formatting (bold, italic, links) within paragraphs.

### 7.2 Parsers & Services ✅
- [x] Build `HtmlViewBuilderService` implementing `IHtmlViewBuilderService` with `ParseHtml` and `DeserializeBlocks` logic.
- [x] Build native MAUI view factory mapping (`BuildViews`) from structured blocks to UI layouts.

### 7.3 Data Persistence & Pipeline Wiring ✅
- [x] Update SQLite schema auto-migration in `AppDatabase.cs` to add `StructuredContent` to the `ExtractionResult` table.
- [x] Wire `HtmlViewBuilderService` into `ExtractionService` to parse and serialize extracted content HTML.
- [x] Add `GenerateDiff` in `ExtractionService` to generate line-by-line differences diffs for change detection updates.

### 7.4 UI & Rendering Integration ✅
- [x] Design dynamic `ContentContainer` vertical stack layout in `ResultDetailsPage.xaml`.
- [x] Wire view code-behind to build and insert native controls dynamically from view model updates.
- [x] Inject HTML rendering service into `ResultDetailsViewModel` and deserialize blocks upon loading result details.
