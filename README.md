# Web2Feed (AiApi)

**Turn static websites without an RSS feed into local feeds — described in plain language, with self-healing extraction and line-by-line diffs. Bring Your Own Gemini API Key (BYOK). No server. No Docker. No subscription.**

- **Platforms (tested locally):** Android (standalone APK, tested on Android API 35 emulator) & Windows (`net8.0-windows10.0.19041.0`)
- **iOS / macOS:** Project targets exist in the `.csproj`, currently untested
- **License:** [MIT](LICENSE)

### Quick Links
- **Download `v0.1.0-beta` (Android standalone APK & Windows x64 portable ZIP):** [GitHub Release `v0.1.0-beta`](https://github.com/abzyweb9999/web2feed/releases/tag/v0.1.0-beta)
- **Windows Scoop (portable x64):** `scoop install https://raw.githubusercontent.com/abzyweb9999/web2feed/main/scoop/web2feed.json`
- **Android auto-updates via Obtainium:** Add the repository URL `https://github.com/abzyweb9999/web2feed` in [Obtainium](https://github.com/ImranR98/Obtainium) to track and install new APK releases automatically.
- **2-Minute BYOK Setup Guide (DE/EN) & Hosted Cloud Waitlist (no API key needed):** [web2feed.mobilies.at](https://web2feed.mobilies.at/?utm_source=github&utm_medium=readme&utm_campaign=sprint1)

---

## Screenshots (Android v0.1.0-beta)

Captured directly from the local Android API 35 emulator E2E test against real static websites (no mockups).

| 1. Add Source in Plain Language | 2. Local Feed & RSS 2.0 Export | 3. Dashboard Overview |
| :---: | :---: | :---: |
| ![Add source in plain language — 30 items detected on Hacker News](docs/screenshots/add-source-natural-language.png) | ![Local feed with extracted items and Export RSS button](docs/screenshots/feed-and-rss-export.png) | ![Dashboard showing 4 sources, 61 extracted items, and 100% success rate](docs/screenshots/dashboard-61-items.png) |
| Describe what to monitor in one sentence — 30 items detected on Hacker News without CSS selectors. | Extracted items stay locally on device and export cleanly to valid RSS 2.0 XML. | 4 active sources, 61 extracted items, 100% success rate in the `v0.1.0-beta` test run. |

---

## Why This Exists

Many useful websites — local clinics, municipal notice boards, clubs, small job boards, and niche announcements — still do not provide an RSS or Atom feed.

Existing options usually force a trade-off:
- **Hosted monitoring SaaS** limits free plans heavily or charges monthly subscriptions.
- **Self-hosted tools** like Changedetection.io or RSSHub are great and mature, but require Docker or a server to run.
- **Manual CSS/XPath selectors** break whenever a site adjusts its layout.

**Web2Feed (AiApi)** is a small, local-first **.NET 8 MAUI** app built for people who only want to monitor **static HTML websites** directly from their device.

---

## Verified Status (v0.1.0-beta)

- **5-site Android emulator E2E test (`pixel_7_-_api_35`):**
  - `https://quotes.toscrape.com/` (SSR): **OK — 10 items**
  - `https://books.toscrape.com/` (SSR): **OK — 20 items**
  - `https://news.ycombinator.com/` (SSR): **OK — 30 items**
  - `https://example.com/` (minimal static HTML): **OK — 1 item**
  - `https://quotes.toscrape.com/js/` (JS-only SPA): **OK — 0 items, no crash, no hallucination**
  - Combined RSS 2.0 export (`web2feed-all.xml`): **valid RSS 2.0 XML, 61 items, 19,742 bytes, 0 fatal crashes**
- **Post-E2E polish (`T-006`):**
  - Honest JS-SPA / 0-item warning status (never reports `"Success! Found 0 items."`) + sharpened `<script>`-dominated SPA detection that preserves minimal static pages like `example.com`.
  - Dynamic field mapping for `Title`, `Description` (handles Gemini field names such as `author`/`quote`, `title`/`price`, `heading`/`text`) and smart RSS title fallbacks (never emits `(no title)`).
  - Accurate `NewResultsCount` tracking on initial saves in `RECENT ACTIVITY`.
  - Multi-line `Vorher:` / `Nachher:` diff engine verified locally (`ExtractComparableText` + `GenerateDiff`).

---

## What Works & What Deliberately Doesn't

### What it does
- **Plain-language monitoring:** Describe what you want to track in a sentence instead of writing CSS or XPath selectors.
- **LLM-assisted extraction & self-healing:** Uses your own Gemini API key to generate HTML extraction workflows and attempt automatic recovery when markup changes.
- **Before/after change diffs:** Preserves line breaks and highlights exact `Vorher:` / `Nachher:` line changes between snapshots.
- **Local RSS 2.0 export:** Generates valid RSS 2.0 XML locally (`System.Xml.Linq`, zero extra NuGet packages) for individual sources or all sources combined and shares via the OS share sheet.
- **Local storage & scheduling:** Stores feeds, rules, and results locally in SQLite and supports scheduled background checks *(subject to OS battery policies)*.

### Honest limitations (by design)
- **No headless browser / no JavaScript rendering:** Web2Feed uses `HttpClient` + `HtmlAgilityPack` / `Fizzler`. JavaScript-heavy single-page apps (SPAs) will not render properly and are flagged honestly.
- **No anti-bot or login bypass:** Sites protected by Cloudflare challenges, CAPTCHAs, or authentication walls will fail. The app surfaces these errors instead of silently returning empty results.
- **Mobile background limits:** On Android (and iOS), OS power-saving modes (e.g., Doze Mode) can delay strict polling intervals.
- **Early-stage software:** Treat this as an early open-source beta under active stabilization. If you need 24/7 server polling or headless browser rendering, **Changedetection.io** in Docker is the better tool.

---

## Tech Stack

- **App Framework:** .NET 8 MAUI (C#, MVVM — 7 XAML pages & ViewModels)
- **Local Database:** SQLite (`sqlite-net-pcl`, with schema migrations)
- **HTML Fetching & Parsing:** `HttpClient`, `HtmlAgilityPack`, `Fizzler.Systems.HtmlAgilityPack`
- **RSS 2.0 Export:** Built-in `System.Xml.Linq.XDocument`
- **AI Extraction & Self-Healing:** Google Gemini REST API (`gemini-3.5-flash-lite`, configurable via Preferences)
- **Secret Storage:** `MAUI SecureStorage`

---

## Build from Source

Requires the **.NET SDK** (verified locally with .NET SDK `9.0.316`) and the **.NET MAUI workload** (`maui-android`, `maui-windows`).

### Android standalone APK (embedded assemblies)
```powershell
dotnet build AiApiApp/AiApiApp.csproj -f net8.0-android -p:EmbedAssembliesIntoApk=true
```
Output APK: `AiApiApp/bin/Debug/net8.0-android/com.companyname.aiapiapp-Signed.apk`

### Windows
```powershell
dotnet build AiApiApp/AiApiApp.csproj -f net8.0-windows10.0.19041.0
```
Output binary: `AiApiApp/bin/Debug/net8.0-windows10.0.19041.0/win10-x64/AiApiApp.exe`

---

## Quick Start (BYOK Setup)

Web2Feed has **no central backend** and **no user account**. All requests go directly from your device to the target websites and to the Google Gemini API using your own key.

1. **Install or build the app** using the commands above.
2. **Create a Gemini API key:** Sign in at [Google AI Studio](https://aistudio.google.com/), go to **Get API key → Create API key**, and choose or create a Google Cloud project.
3. **Configure the model:** Web2Feed defaults to **`gemini-3.5-flash-lite`** *(replacing the deprecated `gemini-2.5-flash`, which Google automatically routes to `gemini-3.5-flash-lite` as of December 1, 2026)*. Check current API quotas at [aistudio.google.com/rate-limit](https://aistudio.google.com/rate-limit) and current pricing at [ai.google.dev/gemini-api/docs/pricing](https://ai.google.dev/gemini-api/docs/pricing).
4. **Add your key in Web2Feed:** Open **Settings → Gemini API Key**, paste your key, and save. It is stored locally in `MAUI SecureStorage`.
5. **Add your first static site:** Enter the URL of a static HTML page, describe what you want extracted in one sentence, test the preview, and confirm to save.

### Important Regional & Terms Note (Not Legal Advice)

Before using a Gemini API key, please review Google's current [Gemini API Additional Terms of Service](https://ai.google.dev/gemini-api/terms):
- **EEA, Switzerland & UK:** Google's terms state that *"You may use only Paid Services when making API Clients available to users in the European Economic Area, Switzerland, or the United Kingdom."* If you are located in one of these regions, link a **Google Cloud Billing account** (with a budget alert if desired) rather than relying solely on the unpaid Free Tier.
- **Age & Intended Use:** Google's terms state that users must be **18+**, and designate Google AI Studio / Gemini API for **professional or business purposes** rather than general consumer use.
- **Training / Privacy:** According to Google's terms, prompts and responses under *Paid Services* (and for users in the EEA, Switzerland, and the UK) are **not** used to train Google's models. Outside those regions, the unpaid Free Tier permits Google to use data for product improvement and training.
- **Never commit or share your API key publicly.**

*(Note: You are also responsible for respecting the terms of service and copyright rules of any website you monitor.)*

---

## Security & Privacy

- **Local-first data:** Watched URLs, extraction workflows, snapshots, and diffs remain in a local SQLite database on your device.
- **Encrypted key storage:** Your Gemini API key is saved using platform-backed `MAUI SecureStorage`.
- **Direct API calls:** Requests to target websites and to the Gemini API leave your device directly — there is no Web2Feed proxy server.
- **No telemetry:** The app does not include tracking or analytics SDKs.

---

## AI Transparency

- **Development:** AI coding tools were used to assist with development, refactoring, testing, and documentation.
- **Runtime:** The app calls the user-supplied Google Gemini API key solely to generate/self-heal HTML extraction workflows and assist content extraction.

---

## Roadmap

*(Subject to real user feedback — no fixed delivery dates.)*

- [x] Stabilized release build & verified 5-site Android emulator E2E test
- [x] Local RSS 2.0 export (per-source & combined)
- [ ] Retry policies (Polly) for transient network errors
- [ ] Local notifications when changes are detected
- [ ] Search & filtering in the feed view
- [ ] CSV / JSON export & expanded dashboard stats

---

## Contributing & Feedback

Bug reports with concrete **non-private static example URLs** that break extraction are welcome. Please do not include personal data, private URLs, or API keys in issues or pull requests.

## License

Licensed under the [MIT License](LICENSE).
