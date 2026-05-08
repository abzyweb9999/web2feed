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
