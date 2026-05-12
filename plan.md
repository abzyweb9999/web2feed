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
- [x] **Structured Output Enhancement**: Update the Gemini prompt and JSON schema to include:
    - `Note`: A natural language explanation or direct response to the user's request.
    - `CanProcess`: A boolean confirming if the AI successfully translated the request into a valid pipeline.
    - *Handling*: If the request is outside app capabilities or requires clarification, `CanProcess` should be false, and `Note` should contain the reasoning/question.
- [x] **Metadata Filtering Heuristics**: Update prompts to instruct Gemini to use `css_selector` prior to `change_detector` whenever possible. This ensures dynamic metadata (e.g., "Page last updated at...") doesn't trigger false positive change alerts.
- [x] **Few-Shot Pattern Library**: Integrate examples in the system prompt for common patterns like "Detector -> Extractor" or "List Item Selection".
- [x] **Internal Debugging Utility**: Add a toggleable, scrollable "Debug Results" area in the `AddSourcePage` (AddRequest View).
    - *Functionality*: Displays the raw JSON pipeline and step-by-step execution results for "Test Runs" to aid prompt tuning.
- [x] **Server-Side Validation**: Implement a validation step in `GeminiIntegrationService` to reject pipelines that attempt extraction without a grounding `css_selector`.

### 6.2 Intelligent Change Detection & State Seeding
*Focus: Eliminating false positives during initial setup and improving state persistence.*
- [ ] **"Test Run" State Seeding**: Modify the "Test Run" logic in `ExtractionService` to capture the initial content hash.
    - *Action*: If the user "Commits" the request after a successful test, save this initial hash as the baseline.
- [ ] **First-Run Behavior Refinement**: Implement a "Silent Initialization" flag for the `change_detector`.
    - *Logic*: If no previous hash exists (and wasn't seeded during test), the first run should store the hash but return `IsChanged: false` to prevent immediate false-positive notifications.
- [ ] **Robust Hash Management**: Ensure `ExtractionWorkflow` state persists the `LastKnownHash` correctly between background execution cycles.

### 6.3 Extensive Testing
- [ ] Test with at least 5 different site layouts (Blogs, E-commerce, News, Static).
- [ ] Test "Detector-only" vs "Detector + Extractor" scenarios.
- [ ] Verify error recovery handles CSS selector "drift" (when a site updates its classes).

### 6.4 UI/UX Polish
- [ ] Add a "Raw AI Output" toggle in the Test results to see the generated JSON.
- [ ] Show the computed hash in the execution logs.
