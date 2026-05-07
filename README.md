# AI Content Extractor - Android App

## Overview

**AI Content Extractor** is an innovative Android application that transforms any website into an intelligent API using AI-powered automation. Users can define what they want from a website, and the app uses Google's Gemini AI to intelligently extract, monitor, and deliver relevant content to a personalized news feed.

## Core Concept

Instead of manually writing scrapers or APIs for each website, users simply:
1. Tell the app what they want from a website
2. The app reads the website content
3. Sends it to Gemini AI with the user's request
4. Gemini returns a set of "extraction steps" the app can execute
5. The app automatically extracts the content and saves it in a personalized feed
6. These workflows run on a schedule to monitor for updates

## Key Features

- **Natural Language Requests**: Users describe what they want in plain English
- **AI-Powered Extraction**: Gemini AI creates extraction workflows based on website structure
- **Automated Monitoring**: Scheduled execution of extraction workflows
- **Error Recovery**: When extraction fails, the app automatically asks Gemini to update the approach
- **Unified Feed**: All extracted content appears in a beautiful, scrollable news feed
- **Workflow Management**: Users can view, edit, and manage their extraction requests
- **History & Tracking**: Keep track of all extracted content and extraction history

## Use Cases

- **Corporate News Monitoring**: Extract news from company websites automatically
- **Doctor's Holiday Updates**: Monitor clinic websites for holiday closures
- **Job Boards**: Track new job postings on specific websites
- **Product Releases**: Get notified when new products are added to websites
- **Real Estate**: Monitor property listings for new additions
- **Sports Results**: Extract scores and results from various sports websites
- **Price Tracking**: Monitor prices across e-commerce sites

## Technical Stack

- **Language**: Kotlin
- **Framework**: Android (MAUI planned migration)
- **UI**: Jetpack Compose (modern Android UI)
- **AI**: Google Gemini API
- **Database**: Room Database (local persistence)
- **Networking**: Retrofit + OkHttp
- **Web Scraping**: Jsoup
- **Scheduling**: WorkManager

## How It Works - User Flow

```
User Input → Website Content → Gemini AI → Extraction Steps → App Execution → Feed
                                    ↓
                          (Error handling & Recovery)
```

### Detailed Flow

1. **User Creates Request**
   - User enters website URL
   - User describes what they want to extract
   - User sets extraction schedule (one-time, daily, hourly, etc.)

2. **First Extraction**
   - App fetches website content
   - Sends to Gemini with user's request
   - Gemini analyzes page structure and returns extraction instructions

3. **Extraction Instructions** (from Gemini)
   - CSS selectors to target elements
   - XPath expressions
   - Text pattern matching rules
   - Data transformation rules

4. **App Executes Workflow**
   - Fetches website
   - Applies extraction rules
   - Parses and formats results
   - Stores in database
   - Adds to user's feed

5. **Scheduled Re-execution**
   - App runs job at scheduled intervals
   - Extracts new content
   - Compares with previous results
   - Alerts user to changes

6. **Error Recovery**
   - If extraction fails → Send error + previous workflow to Gemini
   - Gemini suggests updated extraction steps
   - App attempts extraction again

## Architecture

See [ARCHITECTURE.md](ARCHITECTURE.md) for detailed technical architecture.

See [FEATURES.md](FEATURES.md) for detailed feature specifications.

## Development Roadmap

### Phase 1 (MVP)
- [ ] Basic UI screens
- [ ] Website content fetching
- [ ] Gemini integration for extraction rule generation
- [ ] Simple extraction engine
- [ ] Results feed
- [ ] Local database

### Phase 2
- [ ] Scheduled job execution
- [ ] Error recovery mechanism
- [ ] Notifications
- [ ] Search and filter in feed

### Phase 3
- [ ] Multiple extraction formats (CSV, JSON export)
- [ ] Advanced scheduling (cron syntax)
- [ ] Analytics dashboard
- [ ] Cloud sync

### Phase 4
- [ ] MAUI migration for iOS support
- [ ] Machine learning optimization
- [ ] Community extraction templates
- [ ] Public sharing of workflows

## Getting Started

(Development instructions will be added as project progresses)

## License

(To be determined)
