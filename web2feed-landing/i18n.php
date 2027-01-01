<?php
declare(strict_types=1);

/**
 * Web2Feed (AiApi) — Zweisprachige Texte (nur DE / EN).
 * Standard: Deutsch (oder Englisch bei ?lang=en bzw. Accept-Language: en*).
 */

if (!defined('W2F_APP')) {
    http_response_code(403);
    exit('Forbidden');
}

/**
 * Ermittelt die aktive Sprache ('de' oder 'en').
 */
function w2f_detect_lang(?string $explicit = null): string
{
    $candidate = $explicit ?? (isset($_GET['lang']) && is_string($_GET['lang']) ? $_GET['lang'] : '');
    $candidate = strtolower(trim($candidate));

    if ($candidate === 'de' || $candidate === 'en') {
        return $candidate;
    }

    $accept = strtolower((string) ($_SERVER['HTTP_ACCEPT_LANGUAGE'] ?? ''));
    if ($accept !== '') {
        $primary = trim(explode(',', $accept)[0]);
        if (str_starts_with($primary, 'en')) {
            return 'en';
        }
    }

    return 'de';
}

/**
 * Gibt das Text-Array fuer die gewaehlte Sprache zurueck.
 *
 * @return array<string, string>
 */
function w2f_t(string $lang): array
{
    $messages = [
        'de' => [
            'html_lang' => 'de',
            'page_title' => 'Web2Feed (AiApi) — Websites ohne RSS lokal verfolgen (Beta)',
            'meta_desc' => 'Websites ohne RSS-Feed lokal auf Android & Windows überwachen — mit natürlicher Sprache, Self-Healing und Zeilen-Diffs. BYOK, 0 € Abo.',

            // Navigation
            'nav_usecases' => 'Anwendungsfälle',
            'nav_screenshots' => 'Screenshots',
            'nav_diff' => 'Beispiel-Diff',
            'nav_byok' => 'BYOK-Guide',
            'nav_beta' => 'Beta-Liste',
            'nav_lang_label' => 'Sprache wechseln',

            // Setup-Hinweis (wenn config.php fehlt oder DB nicht erreichbar)
            'setup_banner_title' => 'Lokaler Hinweis (Setup offen):',
            'setup_banner_body' => 'Die Konfigurationsdatei config.php ist noch nicht eingerichtet oder die Datenbank ist aktuell nicht erreichbar. Die Vorschau funktioniert vollständig; Anmeldungen und der anonyme Seitenzähler werden erst nach dem Setup gespeichert.',

            // Status-Meldungen (submit.php PRG-Redirect)
            'status_success' => 'Danke! Du stehst auf der Web2Feed-Beta-Liste. Wir melden uns, sobald ein neuer Test-Build bereitsteht — kein Spam, jederzeit löschbar.',
            'status_doi_pending_setup' => 'Deine Anmeldung wurde mit Status „pending“ vorgemerkt. Hinweis: Double-Opt-In ist aktiviert, der Mailversand muss serverseitig noch angeschlossen werden (es wurde keine E-Mail versendet).',
            'status_already_registered' => 'Diese E-Mail-Adresse steht bereits auf der Beta-Liste. Es wurde nichts doppelt gespeichert.',
            'status_invalid_email' => 'Bitte gib eine gültige E-Mail-Adresse ein.',
            'status_missing_consent' => 'Bitte bestätige das Datenschutz-Häkchen, damit wir deine Anmeldung speichern dürfen.',
            'status_rate_limited' => 'Zu viele Anfragen von diesem Anschluss heute. Bitte versuche es morgen erneut.',
            'status_csrf_invalid' => 'Die Sitzung ist abgelaufen oder ungültig. Bitte lade die Seite neu und sende das Formular noch einmal ab.',
            'status_config_missing' => 'Anmeldungen sind aktuell noch nicht aktiv (config.php fehlt oder ist unvollständig).',
            'status_db_unavailable' => 'Die Datenbank ist momentan nicht erreichbar. Bitte versuche es später erneut.',
            'status_invalid_request' => 'Ungültige Anfrage. Bitte nutze das Beta-Formular direkt auf dieser Seite.',
            'status_error_generic' => 'Beim Speichern ist ein Fehler aufgetreten. Bitte versuche es später erneut.',

            // Hero
            'hero_eyebrow' => 'Open Source (MIT) · v0.1.0-beta · Android & Windows',
            'hero_headline' => 'Websites ohne RSS-Feed automatisch verfolgen — lokal, ohne Abo.',
            'hero_subline' => 'Beschreibe in einem Satz, was du überwachen willst (z. B. Bekanntmachungen, Jobs, Termine). Web2Feed erstellt den Feed, erkennt Design-Änderungen automatisch (Self-Healing) und zeigt dir genaue Vorher/Nachher-Diffs direkt auf Android oder Windows.',
            'trust_1' => 'BYOK · 0 € Abo',
            'trust_2' => 'Kein Docker-Server nötig',
            'trust_3' => 'Daten bleiben lokal am Gerät',
            'trust_4' => 'MIT Open Source',
            'cta_download' => 'Download v0.1.0-beta (GitHub)',
            'cta_waitlist' => 'Updates & Cloud-Warteliste (ohne eigenen Key)',
            'hero_meta_builds' => 'Android Standalone-APK & Windows x64 Portable ZIP',
            'hero_meta_source' => 'Quellcode auf GitHub (MIT)',
            'hero_meta_shots' => 'Echte Screenshots ansehen',

            // Screenshots
            'shots_title' => 'Echte Screenshots aus dem Android-Test (v0.1.0-beta)',
            'shots_subtitle' => 'Ohne Mockups — direkt aus dem lokalen Android-API-35-Emulator-Test mit echten statischen Websites.',
            'shot1_title' => '1. Quelle per Satz anlegen',
            'shot1_caption' => 'Beschreibe einfach, was du brauchst — hier erkennt Web2Feed auf Hacker News automatisch 30 Einträge ohne CSS-Selektoren.',
            'shot1_alt' => 'Web2Feed Android-App: Neue Quelle in natürlicher Sprache anlegen mit 30 gefundenen Einträgen auf Hacker News',
            'shot2_title' => '2. Lokaler Feed & RSS-2.0-Export',
            'shot2_caption' => 'Extrahierte Einträge landen direkt lokal im Feed und lassen sich per „Export RSS“ als valides RSS 2.0 XML exportieren.',
            'shot2_alt' => 'Web2Feed Android-App: Lokaler Feed mit extrahierten Einträgen und Export-RSS-Schaltfläche',
            'shot3_title' => '3. Dashboard-Überblick',
            'shot3_caption' => 'Verifizierter Emulator-Test (v0.1.0-beta): 4 aktive Quellen, 61 extrahierte Einträge und 100 % Erfolgsrate.',
            'shot3_alt' => 'Web2Feed Android-App: Dashboard mit 4 Quellen, 61 extrahierten Einträgen und 100 Prozent Erfolgsrate',

            // Use-Cases
            'usecases_title' => 'Wofür Web2Feed im Alltag gedacht ist',
            'usecases_subtitle' => 'Ohne CSS-Selektoren zu klicken — für klassische HTML-Seiten ohne eigenen RSS-Feed.',
            'uc1_title' => 'Arztpraxis & Gemeinde',
            'uc1_body' => '„Informier mich, wenn neue Ordinationszeiten, Urlaubsdaten oder Amtstafel-Aushänge erscheinen.“',
            'uc2_title' => 'Jobs & Ausschreibungen',
            'uc2_body' => '„Zeig mir nur neue Stellen unter ‚Entwicklung‘, ohne jeden Tag 5 Karriereseiten zu öffnen.“',
            'uc3_title' => 'Vereine, Firmennews & Termine',
            'uc3_body' => '„Sammle lokale News-Seiten ohne RSS an einem Ort — als sauberer Feed statt offener Browser-Tabs.“',

            // Vorher / Nachher Diff
            'diff_title' => 'Der Aha-Moment: Zeilen-genaue Vorher/Nachher-Diffs',
            'diff_badge' => 'Echter Output der Web2Feed-Diff-Engine (lokal verifiziert)',
            'diff_subtitle' => 'Statt „Irgendetwas auf der Seite hat sich geändert“ zeigt dir Web2Feed konkret, welche Zeilen sich unterschieden haben.',
            'diff_before_label' => 'Vorher (Stand gestern)',
            'diff_after_label' => 'Nachher (Änderung erkannt)',
            'diff_before_line1' => 'Ordinationszeiten',
            'diff_before_line2' => 'Vorher: Montag: 08:00–12:00 Uhr',
            'diff_before_line3' => 'Vorher: Freitag: 08:00–11:00 Uhr',
            'diff_after_line1' => 'Ordinationszeiten',
            'diff_after_line2' => 'Nachher: Montag: 09:00–13:00 Uhr',
            'diff_after_line3' => 'Nachher: Freitag: geschlossen (Urlaubsvertretung aktiv)',

            // Transparentes Modell & Grenzen
            'model_title' => 'Warum 0 €? Was kann es — und was nicht?',
            'byok_card_title' => 'BYOK (Bring Your Own Key) — 0 € Abo',
            'byok_card_body' => 'Die App selbst kostet in der Beta 0 € und läuft ohne unseren Server. Für die KI-Extraktion und das Self-Healing hinterlegst du deinen eigenen Gemini-API-Key — direkt im verschlüsselten Gerätespeicher (SecureStorage).',
            'byok_card_point1' => 'Deine überwachten Seiten & Ergebnisse bleiben lokal auf deinem Gerät (SQLite).',
            'byok_card_point2' => 'API-Aufrufe gehen direkt von deinem Gerät an Google — kein Umweg über unser Hosting.',
            'byok_card_point3' => 'Keine künstliche Paywall nach 2–5 Feeds wie bei vielen Cloud-Tools.',
            'limits_card_title' => 'Ehrliche Grenzen (vorab statt späterer Enttäuschung)',
            'limits_card_point1' => 'Kein Headless-Browser / kein JavaScript-Rendering: Reine SPA-/React-Apps und Login-Bereiche werden nicht unterstützt.',
            'limits_card_point2' => 'Kein Cloudflare- / Anti-Bot-Bypass: Stark geschützte Seiten blockieren direkte Abrufe — die App meldet das ehrlich.',
            'limits_card_point3' => 'BYOK-Einrichtung: Du brauchst einen eigenen Gemini-API-Key aus Google AI Studio (ca. 2 Minuten, siehe Guide unten).',
            'limits_card_point4' => 'Mobiles Hintergrund-Limit: Android und iOS drosseln Hintergrund-Abfragen im Energiespar-/Doze-Modus; exakte Takte hängen vom Betriebssystem ab.',

            // KI- & Lizenz-Transparenz
            'transparency_title' => 'Transparenz: KI-Einsatz & Open-Source-Lizenz (MIT)',
            'transparency_ai' => 'KI-Hinweis: Bei der Entwicklung von Web2Feed kam KI-Unterstützung zum Einsatz. Im Betrieb nutzt die App deinen eigenen Gemini-API-Key (Standardmodell: gemini-3.5-flash-lite) zur Erstellung und Selbstheilung von HTML-Extraktionsregeln.',
            'transparency_oss' => 'Open Source (MIT-Lizenz): Der vollständige Quellcode sowie das aktuelle Pre-Release v0.1.0-beta (Android Standalone-APK & Windows x64 Portable ZIP) sind öffentlich auf GitHub verfügbar.',
            'transparency_repo_link' => 'GitHub-Repository (MIT)',
            'transparency_release_link' => 'Release v0.1.0-beta herunterladen',

            // Wartelisten-Formular
            'form_title' => 'Auf die Beta-Liste setzen',
            'form_subtitle' => 'Wir suchen 5–10 ehrliche Tester mit echten statischen Websites ohne RSS.',
            'field_email_label' => 'E-Mail-Adresse',
            'field_email_placeholder' => 'name@beispiel.at',
            'field_platform_label' => 'Bevorzugte Plattform',
            'platform_android' => 'Android',
            'platform_windows' => 'Windows',
            'platform_both' => 'Beides (Android & Windows)',
            'field_wish_label' => 'Welche Website ohne RSS würdest du als Erstes überwachen? (optional)',
            'field_wish_placeholder' => 'z. B. Gemeinde-Amtstafel, Arztpraxis, lokales Jobboard …',
            'field_wish_hint' => 'Max. 255 Zeichen — hilft uns, echte Testseiten zu priorisieren.',
            'field_cloud_label' => 'Interesse an einer gehosteten Cloud-Version ohne eigenen API-Key (z. B. mit Push & JS-Support)?',
            'field_cloud_hint' => 'Optional — hilft uns zu entscheiden, ob sich ein optionales Hosting lohnt (noch kein Kauf!).',
            'field_consent_label' => 'Ich bin einverstanden, dass meine E-Mail-Adresse ausschließlich für Infos zur Web2Feed-Beta gespeichert wird. Jederzeit per Antwort-Mail oder Abmelde-Link löschbar.',
            'form_submit' => 'Auf die Beta-Liste setzen',
            'form_privacy_note' => 'Deine E-Mail liegt auf unserem Hosting (Magenta/AT) und wird nur zur Kontaktaufnahme rund um den Beta-Test genutzt. Kein Tracking, keine Weitergabe, keine Werbe-Newsletter. Details siehe Datenschutz.',
            'form_required_hint' => 'Pflichtfeld',
            'form_disabled_hint' => 'Hinweis: Das Absenden ist erst aktiv, sobald config.php und die MySQL-Datenbank eingerichtet sind.',

            // 4-Schritt BYOK-Guide
            'guide_title' => 'In 2 Minuten deinen eigenen Gemini-API-Key einrichten',
            'guide_subtitle' => 'Kompakter BYOK-Guide für Tester — später auch direkt in den App-Einstellungen verlinkt.',
            'guide_step1_title' => 'Google AI Studio öffnen',
            'guide_step1_body' => 'Rufe aistudio.google.com auf und melde dich mit deinem Google-Konto an.',
            'guide_step1_link' => 'Google AI Studio öffnen (externer Link)',
            'guide_step2_title' => 'API-Key erstellen',
            'guide_step2_body' => 'Klicke auf „Get API key“ → „Create API key“, wähle ein bestehendes Google-Cloud-Projekt oder lege ein neues an. Prüfe vor dem Einsatz die für deine Region gültigen Limits und Abrechnungshinweise unter aistudio.google.com/rate-limit (für EWR/CH/UK siehe wichtiger AGB-Hinweis unten).',
            'guide_step3_title' => 'Key sicher in Web2Feed einfügen',
            'guide_step3_body' => 'Kopiere den Key (beginnt typischerweise mit AIza…), öffne in Web2Feed Einstellungen → Gemini API Key und speichere ihn. Er landet ausschließlich im verschlüsselten Gerätespeicher (SecureStorage) — niemals auf unseren Servern.',
            'guide_step4_title' => 'Erste Seite testen & Modell/Limits kennen',
            'guide_step4_body' => 'Füge eine statische Website hinzu, beschreibe dein Ziel in einem Satz und prüfe den ersten Diff.',
            'guide_model_label' => 'Aktuelles Standardmodell (Stand 12/2026):',
            'guide_copy_btn' => 'Kopieren',
            'guide_copied_btn' => 'Kopiert!',
            'guide_cost_note' => 'Hinweis zu Kosten & Modell (Stand 12/2026): Das frühere Modell gemini-2.5-flash wurde von Google zum 01.12.2026 automatisch auf gemini-3.5-flash-lite umgeleitet. Richtwert Paid-Tier laut Google: ca. 0,10 $ / 1M Input-Tokens und 0,40 $ / 1M Output-Tokens — bei wenigen statischen Seiten oft Cent-Beträge pro Monat (je nach HTML-Größe und Abfrageintervall, Schätzwert ohne Gewähr).',
            'guide_eea_note' => 'Wichtiger EWR-/CH-/UK- & AGB-Hinweis (keine Rechtsberatung): Laut den Gemini API Additional Terms of Service (Stand 23.03.2026) gelten für API-Clients gegenüber Nutzern im EWR, in der Schweiz und im UK unter anderem: (1) Pflicht zu Paid Services (mit Google Cloud Billing verknüpftes Projekt — ein pauschales BYOK-Schlupfloch ist nicht bestätigt), (2) Mindestalter 18+ und (3) Nutzung für berufliche/geschäftliche Zwecke („professional or business purposes, not for consumer use“). Datenschutz-Vorteil: Laut Google werden Prompts und Antworten im EWR/CH/UK sowie im Paid Tier nicht für das Modelltraining verwendet. Bitte prüfe vorab selbst die aktuellen Bedingungen und Preise. Teile deinen API-Key niemals öffentlich!',
            'guide_terms_link_label' => 'Gemini API Terms',
            'guide_pricing_link_label' => 'Gemini API Pricing',

            // Footer
            'footer_tagline' => 'Web2Feed (AiApi) — Lokales Website-Monitoring ohne Abo.',
            'footer_impressum' => 'Impressum',
            'footer_privacy' => 'Datenschutz',
            'footer_guide' => 'BYOK-Guide',
            'footer_no_trackers' => 'Keine externen Fonts · Keine Tracking-Cookies · Keine Drittanbieter-Skripte',

            // Unsubscribe
            'unsub_title' => 'Von der Beta-Liste abmelden',
            'unsub_confirm_intro' => 'Möchtest du deine E-Mail-Adresse dauerhaft von der Web2Feed-Beta-Liste löschen?',
            'unsub_confirm_btn' => 'Ja, dauerhaft abmelden & löschen',
            'unsub_done' => 'Deine Anmeldung wurde dauerhaft aus der Web2Feed-Beta-Liste gelöscht.',
            'unsub_not_found' => 'Dieser Abmelde-Link ist ungültig oder wurde bereits verwendet.',
            'unsub_back' => 'Zurück zur Startseite',
            'unsub_csrf_error' => 'Ungültige Bestätigung. Bitte rufe den Link erneut auf.',
            'unsub_db_error' => 'Abmeldung aktuell nicht möglich (Setup offen oder Datenbank nicht erreichbar).',

            // Legal pages common
            'legal_back' => 'Zurück zur Landingpage',
            'legal_open_notice' => 'Hinweis vor Live-Schaltung: Alle gelb markierten [OFFEN: ...]-Platzhalter müssen vor Veröffentlichung durch die echten Angaben ersetzt werden.',
        ],

        'en' => [
            'html_lang' => 'en',
            'page_title' => 'Web2Feed (AiApi) — Track websites without RSS locally (Beta)',
            'meta_desc' => 'Monitor static websites without RSS locally on Android & Windows — plain-language rules, self-healing, and line-by-line diffs. BYOK, $0 subscription.',

            // Navigation
            'nav_usecases' => 'Use Cases',
            'nav_screenshots' => 'Screenshots',
            'nav_diff' => 'Sample Diff',
            'nav_byok' => 'BYOK Guide',
            'nav_beta' => 'Beta List',
            'nav_lang_label' => 'Switch language',

            // Setup note
            'setup_banner_title' => 'Local note (setup pending):',
            'setup_banner_body' => 'config.php is not configured yet or the database is currently unreachable. The page preview works completely; signups and anonymous view counts are only stored after setup.',

            // Status messages
            'status_success' => 'Thanks! You are on the Web2Feed beta list. We will reach out once a new test build is ready — no spam, removable anytime.',
            'status_doi_pending_setup' => 'Your signup was saved with status "pending". Note: Double-Opt-In is enabled, but mail delivery is not wired up on the server yet (no email was sent).',
            'status_already_registered' => 'This email address is already on the beta list. Nothing was duplicated.',
            'status_invalid_email' => 'Please enter a valid email address.',
            'status_missing_consent' => 'Please tick the privacy consent box so we may store your signup.',
            'status_rate_limited' => 'Too many requests from this connection today. Please try again tomorrow.',
            'status_csrf_invalid' => 'Your session expired or was invalid. Please reload the page and submit the form again.',
            'status_config_missing' => 'Signups are not active yet (config.php is missing or incomplete).',
            'status_db_unavailable' => 'The database is currently unreachable. Please try again later.',
            'status_invalid_request' => 'Invalid request. Please use the beta form directly on this page.',
            'status_error_generic' => 'Something went wrong while saving. Please try again later.',

            // Hero
            'hero_eyebrow' => 'Open Source (MIT) · v0.1.0-beta · Android & Windows',
            'hero_headline' => 'Track websites without an RSS feed — locally, no subscription.',
            'hero_subline' => 'Describe what you want to monitor in plain language (e.g., notices, jobs, schedules). Web2Feed turns it into a feed, attempts automatic self-healing when layouts change, and shows clear before/after diffs right on Android or Windows.',
            'trust_1' => 'BYOK · $0 Subscription',
            'trust_2' => 'No Docker server needed',
            'trust_3' => 'Data stays local on device',
            'trust_4' => 'MIT Open Source',
            'cta_download' => 'Download v0.1.0-beta (GitHub)',
            'cta_waitlist' => 'Updates & Cloud Waitlist (no API key)',
            'hero_meta_builds' => 'Android standalone APK & Windows x64 portable ZIP',
            'hero_meta_source' => 'Source code on GitHub (MIT)',
            'hero_meta_shots' => 'View real screenshots',

            // Screenshots
            'shots_title' => 'Real screenshots from the Android test (v0.1.0-beta)',
            'shots_subtitle' => 'No mockups — captured directly from the local Android API 35 emulator test against real static websites.',
            'shot1_title' => '1. Add a source in plain language',
            'shot1_caption' => 'Describe what you want to track — here Web2Feed automatically detects 30 items on Hacker News with zero CSS selectors.',
            'shot1_alt' => 'Web2Feed Android app: Adding a new source in plain language with 30 detected items on Hacker News',
            'shot2_title' => '2. Local feed & RSS 2.0 export',
            'shot2_caption' => 'Extracted items appear in your local feed and can be exported as valid RSS 2.0 XML using the Export RSS button.',
            'shot2_alt' => 'Web2Feed Android app: Local feed displaying extracted items and the Export RSS button',
            'shot3_title' => '3. Dashboard overview',
            'shot3_caption' => 'Verified emulator test (v0.1.0-beta): 4 active sources, 61 extracted items, and 100% success rate.',
            'shot3_alt' => 'Web2Feed Android app: Dashboard showing 4 sources, 61 extracted items, and 100 percent success rate',

            // Use Cases
            'usecases_title' => 'Built for everyday sites without RSS',
            'usecases_subtitle' => 'No brittle CSS selector clicking — designed for classic static HTML pages.',
            'uc1_title' => 'Local Clinic & Town Notices',
            'uc1_body' => '“Let me know when opening hours, holiday closures, or municipal notices change.”',
            'uc2_title' => 'Jobs & Listings',
            'uc2_body' => '“Show me only new engineering roles without opening 5 career pages every day.”',
            'uc3_title' => 'Clubs, News & Events',
            'uc3_body' => '“Gather local sites without RSS in one clean feed instead of keeping tabs open.”',

            // Before / After Diff
            'diff_title' => 'The aha moment: line-by-line before/after diffs',
            'diff_badge' => 'Real output from the Web2Feed diff engine (locally verified)',
            'diff_subtitle' => 'Instead of vague “something changed” alerts, Web2Feed highlights the exact lines that differed.',
            'diff_before_label' => 'Before (yesterday)',
            'diff_after_label' => 'After (change detected)',
            'diff_before_line1' => 'Clinic Opening Hours',
            'diff_before_line2' => 'Vorher: Monday: 08:00–12:00',
            'diff_before_line3' => 'Vorher: Friday: 08:00–11:00',
            'diff_after_line1' => 'Clinic Opening Hours',
            'diff_after_line2' => 'Nachher: Monday: 09:00–13:00',
            'diff_after_line3' => 'Nachher: Friday: closed (holiday cover active)',

            // Model & Honest Limits
            'model_title' => 'Why $0? What it can do — and what it cannot',
            'byok_card_title' => 'BYOK (Bring Your Own Key) — $0 Subscription',
            'byok_card_body' => 'The app itself is $0 during beta and runs without our backend. For AI extraction and self-healing you bring your own Gemini API key — stored locally in encrypted device storage (SecureStorage).',
            'byok_card_point1' => 'Your tracked pages and extracted items stay locally on your device (SQLite).',
            'byok_card_point2' => 'API requests go straight from your device to Google — never through our server.',
            'byok_card_point3' => 'No artificial 2–5 feed paywall like many hosted SaaS tools.',
            'limits_card_title' => 'Honest limitations (upfront)',
            'limits_card_point1' => 'No headless browser / no JS rendering: Heavy SPA/React apps and login-gated areas are not supported.',
            'limits_card_point2' => 'No Cloudflare or anti-bot bypass: Strongly protected pages block direct fetches — the app reports that honestly.',
            'limits_card_point3' => 'BYOK friction: You need your own Gemini API key from Google AI Studio (~2 min setup, see guide below).',
            'limits_card_point4' => 'Mobile background limits: Android and iOS throttle background polling (Doze / battery optimization); exact intervals depend on the OS.',

            // AI & Open Source Transparency
            'transparency_title' => 'Transparency: AI usage & open-source license (MIT)',
            'transparency_ai' => 'AI disclosure: AI assistance was used during development. At runtime, the app calls your own Gemini API key (default model: gemini-3.5-flash-lite) to create and self-heal HTML extraction rules.',
            'transparency_oss' => 'Open Source (MIT License): The full source code and current pre-release v0.1.0-beta (Android standalone APK & Windows x64 portable ZIP) are publicly available on GitHub.',
            'transparency_repo_link' => 'GitHub repository (MIT)',
            'transparency_release_link' => 'Download release v0.1.0-beta',

            // Beta Waitlist Form
            'form_title' => 'Join the beta list',
            'form_subtitle' => 'Looking for 5–10 honest testers with real static sites that lack RSS.',
            'field_email_label' => 'Email address',
            'field_email_placeholder' => 'name@example.com',
            'field_platform_label' => 'Preferred platform',
            'platform_android' => 'Android',
            'platform_windows' => 'Windows',
            'platform_both' => 'Both (Android & Windows)',
            'field_wish_label' => 'Which site without RSS would you monitor first? (optional)',
            'field_wish_placeholder' => 'e.g. local clinic, town board, niche job page …',
            'field_wish_hint' => 'Max 255 characters — helps us prioritize real test sites.',
            'field_cloud_label' => 'Interested in a hosted cloud option without bringing your own API key (e.g., push alerts & JS support)?',
            'field_cloud_hint' => 'Optional — helps us decide whether hosting is worth building (not a purchase!).',
            'field_consent_label' => 'I agree that my email address may be stored solely for updates about the Web2Feed beta. Removable anytime by reply or unsubscribe link.',
            'form_submit' => 'Join the beta list',
            'form_privacy_note' => 'Your email is stored on our hosting (Magenta/Austria) strictly to contact you about the beta. No tracking, no sharing, no marketing newsletters. See Privacy Policy.',
            'form_required_hint' => 'Required',
            'form_disabled_hint' => 'Note: Submissions become active once config.php and the MySQL database are set up.',

            // 4-Step BYOK Guide
            'guide_title' => 'Set up your own Gemini API key in 2 minutes',
            'guide_subtitle' => 'Quick BYOK guide for testers — also linked from the in-app settings later.',
            'guide_step1_title' => 'Open Google AI Studio',
            'guide_step1_body' => 'Visit aistudio.google.com and sign in with your Google account.',
            'guide_step1_link' => 'Open Google AI Studio (external link)',
            'guide_step2_title' => 'Create an API key',
            'guide_step2_body' => 'Click “Get API key” → “Create API key”, select an existing Google Cloud project, or create a new one. Check the quotas and billing requirements for your region at aistudio.google.com/rate-limit (for EEA/CH/UK, see the important terms note below).',
            'guide_step3_title' => 'Save the key inside Web2Feed',
            'guide_step3_body' => 'Copy the key (typically starts with AIza…), open Settings → Gemini API Key in Web2Feed, and save it. It is stored solely in encrypted device storage (SecureStorage) — never on our servers.',
            'guide_step4_title' => 'Test your first site & understand limits',
            'guide_step4_body' => 'Add a static website, describe what you want to track in one sentence, and check your first diff.',
            'guide_model_label' => 'Current default model (as of 12/2026):',
            'guide_copy_btn' => 'Copy',
            'guide_copied_btn' => 'Copied!',
            'guide_cost_note' => 'Model & cost note (12/2026): Google automatically redirected gemini-2.5-flash to gemini-3.5-flash-lite as of Dec 1, 2026. Paid-tier ballpark according to Google: ~$0.10 / 1M input tokens and ~$0.40 / 1M output tokens — often cents per month for a handful of static pages (depending on HTML size and polling interval, estimate only).',
            'guide_eea_note' => 'Important EEA/CH/UK & terms note (not legal advice): Under Google’s Gemini API Additional Terms of Service (March 23, 2026), API clients serving users in the EEA, Switzerland, and the UK are subject to: (1) Paid Services requirement (a project linked to Google Cloud Billing — no confirmed BYOK loophole), (2) minimum age 18+, and (3) “professional or business purposes, not for consumer use”. Privacy advantage: Google states that prompts and responses in the EEA/CH/UK and on Paid Tier are not used for model training. Please review the current terms and pricing yourself before using the API. Never share your API key publicly!',
            'guide_terms_link_label' => 'Gemini API Terms',
            'guide_pricing_link_label' => 'Gemini API Pricing',

            // Footer
            'footer_tagline' => 'Web2Feed (AiApi) — Local website monitoring without a subscription.',
            'footer_impressum' => 'Legal Notice',
            'footer_privacy' => 'Privacy Policy',
            'footer_guide' => 'BYOK Guide',
            'footer_no_trackers' => 'No external fonts · No tracking cookies · No third-party scripts',

            // Unsubscribe
            'unsub_title' => 'Unsubscribe from the beta list',
            'unsub_confirm_intro' => 'Do you want to permanently remove your email address from the Web2Feed beta list?',
            'unsub_confirm_btn' => 'Yes, permanently unsubscribe & delete',
            'unsub_done' => 'Your signup has been permanently deleted from the Web2Feed beta list.',
            'unsub_not_found' => 'This unsubscribe link is invalid or has already been used.',
            'unsub_back' => 'Back to home page',
            'unsub_csrf_error' => 'Invalid confirmation. Please reopen the link.',
            'unsub_db_error' => 'Unsubscribe is currently unavailable (setup pending or database unreachable).',

            // Legal pages common
            'legal_back' => 'Back to landing page',
            'legal_open_notice' => 'Pre-launch notice: Replace all highlighted [OFFEN: ...] placeholders with verified real details before publishing.',
        ],
    ];

    return $messages[$lang] ?? $messages['de'];
}
