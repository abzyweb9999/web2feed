<?php
declare(strict_types=1);

define('W2F_APP', true);

require_once __DIR__ . '/db.php';
require_once __DIR__ . '/i18n.php';

w2f_send_security_headers();

$lang = w2f_detect_lang();
$t = w2f_t($lang);

$homeUrl = w2f_url('index.php', ['lang' => $lang]);
$deUrl = w2f_url('datenschutz.php', ['lang' => 'de']);
$enUrl = w2f_url('datenschutz.php', ['lang' => 'en']);
$impressumUrl = w2f_url('impressum.php', ['lang' => $lang]);
?>
<!DOCTYPE html>
<html lang="<?= w2f_e($t['html_lang']) ?>">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title><?= w2f_e($t['footer_privacy']) ?> — Web2Feed (AiApi)</title>
    <link rel="stylesheet" href="assets/style.css">
</head>
<body>
    <header class="site-header">
        <div class="container header-inner">
            <a class="brand" href="<?= w2f_e($homeUrl) ?>">
                <span>Web2Feed <small>(AiApi)</small></span>
            </a>
            <nav class="header-nav">
                <a href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['legal_back']) ?></a>
                <div class="lang-switch" role="group" aria-label="<?= w2f_e($t['nav_lang_label']) ?>">
                    <a href="<?= w2f_e($deUrl) ?>" hreflang="de" class="<?= $lang === 'de' ? 'active' : '' ?>">DE</a>
                    <a href="<?= w2f_e($enUrl) ?>" hreflang="en" class="<?= $lang === 'en' ? 'active' : '' ?>">EN</a>
                </div>
            </nav>
        </div>
    </header>

    <main class="section">
        <div class="container legal-article">
            <div class="banner banner-warn" role="note">
                <?= w2f_e($t['legal_open_notice']) ?>
            </div>

            <?php if ($lang === 'en'): ?>
                <h1>Privacy Policy</h1>
                <p><em>Draft — replace all placeholders and verify against your actual hosting setup before going live (not legal advice).</em></p>

                <h2>1. Controller</h2>
                <p>
                    <span class="placeholder-open">[OFFEN: Full name / Company name]</span><br>
                    <span class="placeholder-open">[OFFEN: Postal address, Austria]</span><br>
                    Contact for privacy requests: <span class="placeholder-open">[OFFEN: Real contact email address]</span>
                </p>

                <h2>2. Hosting &amp; Processor</h2>
                <p>
                    This website is hosted on Magenta Plesk web hosting (Austria).
                    <span class="placeholder-open">[OFFEN: Verify Magenta / T-Mobile Austria DPA (AVV) and server log retention period]</span>
                </p>

                <h2>3. Beta Waitlist Signup</h2>
                <p>When you submit the beta waitlist form, we store the following fields in our MySQL database:</p>
                <ul class="clean-list">
                    <li>Email address (required),</li>
                    <li>Preferred platform (<code>android</code>, <code>windows</code>, or <code>both</code>),</li>
                    <li>Optional website wish (<code>first_site_wish</code>),</li>
                    <li>Optional hosted-cloud interest flag (<code>cloud_interest</code>),</li>
                    <li>Selected language (<code>de</code>/<code>en</code>) and optional campaign tags (<code>utm_source</code>, <code>utm_medium</code>, <code>utm_campaign</code>),</li>
                    <li>Consent timestamp (<code>consent_at</code>), creation timestamp (<code>created_at</code>), and a random unsubscribe token.</li>
                </ul>
                <p>
                    <strong>Legal basis:</strong> Your explicit consent (Art. 6(1)(a) GDPR).<br>
                    <strong>Retention:</strong> <span class="placeholder-open">[OFFEN: Define retention period, e.g., until beta ends or deletion request]</span>.
                    You can revoke your consent and delete your entry anytime via reply email or your unsubscribe link.
                </p>

                <h2>4. No Tracking Cookies, No External CDNs</h2>
                <p>
                    This site loads <strong>no</strong> external fonts (system font stack), <strong>no</strong> third-party scripts, and <strong>no</strong> tracking or advertising cookies.
                    Only one technically necessary session cookie (<code>w2f_sid</code>, <code>HttpOnly</code>, <code>SameSite=Lax</code>, <code>Secure</code> over HTTPS) is used to protect the signup form against CSRF attacks and preserve form inputs on validation errors.
                </p>

                <h2>5. Anonymous Page View Counter &amp; Rate Limiting</h2>
                <ul class="clean-list">
                    <li><strong>Anonymous page views:</strong> Aggregated per date, language, and sanitized UTM parameters (<code>page_views</code> table). No IP addresses and no cookies are stored for analytics.</li>
                    <li><strong>Rate limiting:</strong> To prevent form abuse, we store a daily rotating SHA-256 hash (secret salt + UTC date + IP address) in <code>rate_limits</code> — never plaintext IP addresses. Entries older than 2 days are automatically purged on subsequent submissions.</li>
                </ul>

                <h2>6. Data Flow Inside the Web2Feed App (BYOK)</h2>
                <p>
                    In the app itself, monitored websites, extraction results, and your Gemini API key stay locally on your device (SQLite / <code>SecureStorage</code>).
                    API requests go directly from your device to Google’s Gemini API.
                    Under Google’s Gemini API Additional Terms of Service (March 23, 2026), API clients serving EEA/CH/UK users are subject to Paid Services, 18+ age, and professional/business use requirements; Google states that prompts and responses in the EEA/CH/UK and on Paid Tier are not used for model training (not legal advice — see <a href="https://ai.google.dev/gemini-api/terms" target="_blank" rel="noopener noreferrer">Gemini API Terms</a>).
                </p>

                <h2>7. Your Rights</h2>
                <p>
                    Under the GDPR you have the right to access, rectification, erasure, restriction, data portability, objection, and withdrawal of consent.
                    You also have the right to lodge a complaint with a supervisory authority (in Austria: <em>Österreichische Datenschutzbehörde</em> — <span class="placeholder-open">[OFFEN: Verify current address/URL of DSB Austria]</span>).
                </p>
            <?php else: ?>
                <h1>Datenschutzerklärung</h1>
                <p><em>Entwurf — vor Live-Schaltung alle Platzhalter ersetzen und rechtlich/technisch gegen das echte Hosting prüfen (keine Rechtsberatung).</em></p>

                <h2>1. Verantwortlicher</h2>
                <p>
                    <span class="placeholder-open">[OFFEN: Vollständiger Name / Firmenname]</span><br>
                    <span class="placeholder-open">[OFFEN: Anschrift in Österreich]</span><br>
                    Kontakt für Datenschutzanfragen: <span class="placeholder-open">[OFFEN: Echte Kontakt-E-Mail-Adresse]</span>
                </p>

                <h2>2. Hosting &amp; Auftragsverarbeitung</h2>
                <p>
                    Diese Website wird auf einem Magenta Plesk Webhost (Österreich) betrieben.
                    <span class="placeholder-open">[OFFEN: Auftragsverarbeitungsvertrag (AVV) mit Magenta / T-Mobile Austria sowie Server-Log-Speicherdauer prüfen]</span>
                </p>

                <h2>3. Beta-Wartelisten-Anmeldung</h2>
                <p>Beim Absenden des Wartelisten-Formulars speichern wir folgende Angaben in unserer MySQL-Datenbank:</p>
                <ul class="clean-list">
                    <li>E-Mail-Adresse (Pflichtfeld),</li>
                    <li>gewünschte Plattform (<code>android</code>, <code>windows</code> oder <code>both</code>),</li>
                    <li>optionaler Website-Wunsch (<code>first_site_wish</code>),</li>
                    <li>optionales Cloud-Interesse-Flag (<code>cloud_interest</code>),</li>
                    <li>Sprache (<code>de</code>/<code>en</code>) sowie optionale Kampagnen-Parameter (<code>utm_source</code>, <code>utm_medium</code>, <code>utm_campaign</code>),</li>
                    <li>Zeitpunkt der Einwilligung (<code>consent_at</code>), Erstellungsdatum (<code>created_at</code>) und ein zufälliges Abmelde-Token.</li>
                </ul>
                <p>
                    <strong>Rechtsgrundlage:</strong> Deine ausdrückliche Einwilligung (Art. 6 Abs. 1 lit. a DSGVO).<br>
                    <strong>Speicherdauer:</strong> <span class="placeholder-open">[OFFEN: Konkrete Löschfrist festlegen, z. B. bis Ende der Beta oder auf Löschanfrage]</span>.
                    Die Einwilligung kann jederzeit per Antwort-Mail oder Abmelde-Link widerrufen und der Eintrag gelöscht werden.
                </p>

                <h2>4. Keine Tracking-Cookies, keine externen CDNs</h2>
                <p>
                    Diese Seite lädt <strong>keine</strong> externen Schriftarten (System-Font-Stack), <strong>keine</strong> Drittanbieter-Skripte und setzt <strong>keine</strong> Tracking- oder Werbe-Cookies.
                    Lediglich ein technisch notwendiges Session-Cookie (<code>w2f_sid</code>, <code>HttpOnly</code>, <code>SameSite=Lax</code>, <code>Secure</code> bei HTTPS) wird für den CSRF-Schutz des Formulars und das Beibehalten von Eingaben bei Validierungsfehlern eingesetzt.
                </p>

                <h2>5. Anonymer Seitenaufruf-Zähler &amp; Rate-Limit</h2>
                <ul class="clean-list">
                    <li><strong>Anonyme Seitenaufrufe:</strong> Aggregiert je Datum, Sprache und bereinigten UTM-Parametern (Tabelle <code>page_views</code>). Es werden keine IP-Adressen und keine Cookies zur Reichweitenmessung gespeichert.</li>
                    <li><strong>Rate-Limit (Spamschutz):</strong> Zum Schutz vor Missbrauch speichern wir einen täglich wechselnden SHA-256-Hash (geheimer Salt + UTC-Datum + IP-Adresse) in <code>rate_limits</code> — keine Klartext-IPs. Einträge älter als 2 Tage werden bei neuen Anfragen automatisch gelöscht.</li>
                </ul>

                <h2>6. Datenfluss in der Web2Feed-App (BYOK)</h2>
                <p>
                    In der App selbst bleiben überwachte Websites, Extraktionsergebnisse und dein Gemini-API-Key lokal auf deinem Gerät (SQLite / <code>SecureStorage</code>).
                    API-Aufrufe gehen direkt von deinem Gerät an Google Gemini.
                    Laut den Gemini API Additional Terms of Service (Stand 23.03.2026) gelten für API-Clients gegenüber Nutzern im EWR/CH/UK unter anderem Paid-Services-Pflicht, 18+-Mindestalter sowie Nutzung für berufliche/geschäftliche Zwecke; laut Google werden Prompts und Antworten im EWR/CH/UK sowie im Paid Tier nicht für das Modelltraining genutzt (keine Rechtsberatung — siehe <a href="https://ai.google.dev/gemini-api/terms" target="_blank" rel="noopener noreferrer">Gemini API Terms</a>).
                </p>

                <h2>7. Deine Rechte</h2>
                <p>
                    Du hast nach der DSGVO das Recht auf Auskunft, Berichtigung, Löschung, Einschränkung der Verarbeitung, Datenübertragbarkeit, Widerspruch sowie Widerruf deiner Einwilligung.
                    Zudem besteht ein Beschwerderecht bei der zuständigen Aufsichtsbehörde (in Österreich: <em>Österreichische Datenschutzbehörde</em> — <span class="placeholder-open">[OFFEN: Aktuelle Anschrift/URL der DSB Österreich eintragen und prüfen]</span>).
                </p>
            <?php endif; ?>

            <p><a href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['legal_back']) ?></a></p>
        </div>
    </main>

    <footer class="site-footer">
        <div class="container">
            <div class="footer-inner">
                <span><?= w2f_e($t['footer_tagline']) ?></span>
                <div class="footer-links">
                    <a href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['legal_back']) ?></a>
                    <a href="<?= w2f_e($impressumUrl) ?>"><?= w2f_e($t['footer_impressum']) ?></a>
                </div>
            </div>
            <p class="footer-meta"><?= w2f_e($t['footer_no_trackers']) ?></p>
        </div>
    </footer>
</body>
</html>
