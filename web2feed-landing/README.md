# Web2Feed (AiApi) — Landingpage & Warteliste (`web2feed.mobilies.at`)

Schlankes, DSGVO-freundliches **PHP 8 + MySQL**-Paket für das Magenta Plesk Webhosting.  
Kein Framework, kein Composer, kein Node-Build, keine externen CDNs/Fonts, keine Tracking-Cookies.

> **Wichtig:** Noch **nicht live** schalten, solange keine Freigabe (`FRG-001`) vorliegt und die offenen `[OFFEN: ...]`-Platzhalter in `impressum.php` & `datenschutz.php` ausgefüllt sind.

---

## 1. Dateistruktur

| Datei | Zweck |
| :--- | :--- |
| `index.php` | Zweisprachige 1-Seiten-Landingpage (`?lang=de\|en`), Hero, Use-Cases, Beispiel-Diff, BYOK & Grenzen, Formular, 4-Schritt-BYOK-Guide |
| `submit.php` | `POST`-Endpunkt mit CSRF-Check, Honeypot, DB-Rate-Limit (Tages-Hash ohne Klartext-IP), PDO Prepared Statements, DOI-Flag (`false` Default), PRG-Redirect (`303`) |
| `unsubscribe.php` | 2-Schritt-Abmelde- & Löschseite per zufälligem 64-Hex-Token (`GET` zeigt Bestätigung, `POST` + CSRF löscht Eintrag) |
| `impressum.php` | Impressum-Vorlage (AT/EU) mit klaren `[OFFEN: ...]`-Platzhaltern |
| `datenschutz.php` | Datenschutz-Vorlage (AT/EU) inkl. Beschreibung von `page_views`, `rate_limits`, `w2f_sid`-Cookie & BYOK-Hinweis |
| `i18n.php` | Kompaktes DE/EN-Text-Array inkl. `gemini-3.5-flash-lite` & aktuellem EWR-/CH-/UK-AGB-Hinweis (`UEB-007`) |
| `db.php` | Sicherheits-Header, Session-Härtung, CSRF, UTM-Bereinigung, anonymer Zähler, Rate-Limit-Hash, PDO-Singleton |
| `config.sample.php` | Beispiel-Konfiguration ohne echte Passwörter (**als `config.php` kopieren**, steht in `.gitignore`) |
| `schema.sql` | MySQL 8 / MariaDB Schema (`signups`, `page_views`, `rate_limits`) |
| `.htaccess` | Apache/Plesk Schutzregeln, Zugriffssperre auf interne Dateien, Sicherheits-Header, Asset-Caching |
| `.gitignore` | Schützt `config.php`, Logs und lokale Backups vor Git-Commits |
| `assets/style.css` | Responsive Vanilla CSS, System-Font-Stack, Dark-Mode via `prefers-color-scheme` |
| `assets/app.js` | Optionales Vanilla JS (Smooth-Scroll, Copy-Button für Modellname, Zeichenzähler) — Seite läuft 100 % ohne JS |

---

## 2. Deploy-Checkliste für Daniel (`WebhostController` / Magenta Plesk)

1. **Freie MySQL-Datenbank prüfen / anlegen:**
   - In Plesk prüfen, welche der 2 vorhandenen MySQL-DBs frei ist (oder neue anlegen, falls Kontingent vorhanden).
   - Zeichensatz: `utf8mb4` / `utf8mb4_unicode_ci`.
2. **`schema.sql` importieren:**
   - Über phpMyAdmin (Tab *Importieren*) oder MySQL-CLI importieren.
   - Prüfen, ob die 3 Tabellen `signups`, `page_views` und `rate_limits` angelegt wurden.
3. **`config.php` lokal aus `config.sample.php` erstellen:**
   - `config.sample.php` → `config.php` kopieren (**niemals** in Git committen!).
   - `db.host`, `db.port`, `db.name`, `db.user`, `db.pass` eintragen.
   - `rate_limit_salt` auf einen langen Zufallswert setzen (PowerShell):
     ```powershell
     -join ((48..57)+(65..90)+(97..122) | Get-Random -Count 48 | ForEach-Object {[char]$_})
     ```
   - `doi_enabled` vorerst auf `false` lassen (siehe Abschnitt 4).
4. **Rechtliche Platzhalter & Launch-Inhalte ersetzen:**
   - Alle `[OFFEN: ...]`-Stellen in `impressum.php` und `datenschutz.php` durch echte Angaben ersetzen (inkl. AVV/Speicherdauer/DSB-Link).
   - Vor öffentlichem Launch den **Beispiel-Diff** in `i18n.php` (`diff_before_*` / `diff_after_*`) durch einen **echten Test-Diff** aus der App ersetzen und das Hinweis-Badge anpassen.
   - Sobald fertig: Link zum echten 60-Sekunden-Demo-Video ergänzen.
5. **Subdomain & SSL prüfen:**
   - `web2feed.mobilies.at` in Plesk anlegen, PHP 8.x aktivieren, Let's-Encrypt-Zertifikat (HTTPS) erzwingen.
6. **Upload via `WebhostController` (erst nach `FRG-001`!):**
   - Inhalt dieses Ordners (inkl. `.htaccess` und konfigurierter `config.php`, **ohne** `.git`) in das Webroot von `web2feed.mobilies.at` hochladen.
   - Optional: `README.md`, `schema.sql`, `config.sample.php` und `.gitignore` gar nicht erst mit hochladen (sind zusätzlich über `.htaccess` gesperrt).

---

## 3. Manuelle Test-Checkliste nach dem Deploy

- [ ] Startseite lädt unter `https://web2feed.mobilies.at/` ohne Fehler, ohne gelben Setup-Hinweis.
- [ ] Browser-DevTools (*Network*): **0 externe Requests** (keine Google Fonts, kein CDN, keine Drittanbieter-Skripte).
- [ ] Browser-DevTools (*Application → Cookies*): nur `w2f_sid` (`HttpOnly`, `Secure`, `SameSite=Lax`).
- [ ] Sprachumschaltung `?lang=de` / `?lang=en` funktioniert und behält `?utm_source=...` bei.
- [ ] Beta-Anmeldung (Happy Path) speichert Zeile in `signups` mit `consent_at`, `platform`, `first_site_wish`, `cloud_interest`, UTM-Feldern und 64-Hex `unsubscribe_token`.
- [ ] Zweite Anmeldung mit gleicher E-Mail → freundliche Meldung „bereits registriert“ (kein Duplikat, kein SQL-Fehler).
- [ ] Ungültige E-Mail / fehlendes Consent-Häkchen → saubere Fehlermeldung, Eingaben bleiben erhalten.
- [ ] Honeypot (`website_url` gefüllt) → wird nicht in `signups` gespeichert.
- [ ] Seitenaufruf mit `?utm_source=test&utm_medium=check&utm_campaign=sprint1` erhöht `hits` in `page_views` **ohne** IP-Speicherung.
- [ ] Rate-Limit erzeugt Eintrag in `rate_limits` mit 64-Hex SHA-256 `ip_day_hash` (**keine** Klartext-IP!).
- [ ] Abmelde-Link `unsubscribe.php?token=<token>` zeigt zuerst Bestätigung (`GET`) und löscht den Eintrag erst nach Klick (`POST` + CSRF).
- [ ] Dark Mode (`prefers-color-scheme: dark`) und mobile Ansicht (~375 px) sehen sauber aus.
- [ ] Mit deaktiviertem JavaScript funktioniert die Seite inkl. Formular zu 100 %.

---

## 4. Double-Opt-In (`doi_enabled`)

- Standard in `config.sample.php`: **`'doi_enabled' => false`**.
- Es wird **bewusst kein Fake-Mailversand** simuliert.
- Wenn Double-Opt-In für den öffentlichen EWR-Betrieb aktiviert werden soll:
  1. Echten Mailversand (z. B. SMTP über eine Plesk-Mailbox, Zugangsdaten nur in `config.php`) an `submit.php` anbinden.
  2. Neuen Endpunkt `confirm.php?token=<doi_token>` ergänzen, der `doi_status = 'confirmed'` und `doi_confirmed_at = UTC_TIMESTAMP()` setzt.
  3. Erst danach `'doi_enabled' => true` setzen und Ende-zu-Ende testen.

---

## 5. SQL-Export-Abfragen für `kennzahlen/`

```sql
-- 1) Gesamtanzahl Anmeldungen + Cloud-Interesse-Signal
SELECT
    COUNT(*) AS total_signups,
    SUM(cloud_interest) AS cloud_interest_yes,
    ROUND(100 * SUM(cloud_interest) / NULLIF(COUNT(*), 0), 1) AS cloud_interest_pct
FROM signups;

-- 2) Verteilung nach Plattform & Sprache
SELECT platform, lang, COUNT(*) AS signups
FROM signups
GROUP BY platform, lang
ORDER BY signups DESC;

-- 3) Anmeldungen nach UTM-Kanal
SELECT
    COALESCE(utm_source, 'direct') AS utm_source,
    COALESCE(utm_medium, 'none') AS utm_medium,
    COALESCE(utm_campaign, 'none') AS utm_campaign,
    COUNT(*) AS signups,
    SUM(cloud_interest) AS cloud_interest_yes
FROM signups
GROUP BY utm_source, utm_medium, utm_campaign
ORDER BY signups DESC;

-- 4) Anonyme Seitenaufrufe nach Kanal & Tag
SELECT view_date, lang, utm_source, utm_medium, utm_campaign, SUM(hits) AS total_hits
FROM page_views
GROUP BY view_date, lang, utm_source, utm_medium, utm_campaign
ORDER BY view_date DESC, total_hits DESC;

-- 5) Gewuenschte Test-Websites (ohne E-Mail fuer interne Priorisierung)
SELECT created_at, platform, cloud_interest, first_site_wish
FROM signups
WHERE first_site_wish IS NOT NULL AND first_site_wish <> ''
ORDER BY created_at DESC;
```

---

## 6. Sicherheitshinweise

- `config.php` **niemals** in Git committen oder per Chat/Markdown teilen.
- Bei Verdacht auf Leak `rate_limit_salt` und DB-Passwort sofort rotieren.
- Direkten Zugriff auf `config.php`, `db.php`, `i18n.php` und `schema.sql` blockiert sowohl `.htaccess` als auch der `W2F_APP`-Guard in PHP.
- Es werden keine Debug-/Stacktrace-Ausgaben im Browser erzeugt; technische Fehler landen ausschließlich im Server-`error_log`.
