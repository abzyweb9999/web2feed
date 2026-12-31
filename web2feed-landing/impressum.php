<?php
declare(strict_types=1);

define('W2F_APP', true);

require_once __DIR__ . '/db.php';
require_once __DIR__ . '/i18n.php';

w2f_send_security_headers();

$lang = w2f_detect_lang();
$t = w2f_t($lang);

$homeUrl = w2f_url('index.php', ['lang' => $lang]);
$deUrl = w2f_url('impressum.php', ['lang' => 'de']);
$enUrl = w2f_url('impressum.php', ['lang' => 'en']);
$privacyUrl = w2f_url('datenschutz.php', ['lang' => $lang]);
?>
<!DOCTYPE html>
<html lang="<?= w2f_e($t['html_lang']) ?>">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title><?= w2f_e($t['footer_impressum']) ?> — Web2Feed (AiApi)</title>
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
                <h1>Legal Notice (Impressum)</h1>
                <p><em>Information pursuant to § 5 E-Commerce Act (ECG) and § 25 Media Act (Austria) / applicable EU requirements.</em></p>

                <h2>Operator / Media Owner</h2>
                <p>
                    <span class="placeholder-open">[OFFEN: Full name / Company name]</span><br>
                    <span class="placeholder-open">[OFFEN: Street and house number]</span><br>
                    <span class="placeholder-open">[OFFEN: Postal code, city, country (e.g., Austria)]</span>
                </p>

                <h2>Contact</h2>
                <p>
                    Email: <span class="placeholder-open">[OFFEN: Real contact email address]</span><br>
                    Phone (if applicable): <span class="placeholder-open">[OFFEN: Phone number or note if not required]</span>
                </p>

                <h2>Additional Legal Details (if applicable)</h2>
                <p>
                    VAT ID / Business registration: <span class="placeholder-open">[OFFEN: UID / FN / Supervisory authority or remove if private non-commercial project]</span><br>
                    Purpose of website: <span class="placeholder-open">[OFFEN: Brief editorial/purpose statement per § 25 MedienG]</span>
                </p>

                <h2>AI &amp; License Notice</h2>
                <p>
                    This page informs about the early beta of Web2Feed (AiApi). AI assistance was used during development, and the app itself uses the user’s own Gemini API key (BYOK). Planned license: MIT Open Source (after security cleanup).
                </p>

                <h2>Liability for External Links</h2>
                <p>
                    External links (e.g., Google AI Studio, Gemini API Terms &amp; Pricing) lead to third-party content outside our control.
                    <span class="placeholder-open">[OFFEN: Have legal wording verified before public launch]</span>
                </p>
            <?php else: ?>
                <h1>Impressum</h1>
                <p><em>Angaben gemäß § 5 E-Commerce-Gesetz (ECG) und Offenlegung gemäß § 25 Mediengesetz (Österreich).</em></p>

                <h2>Betreiber / Medieninhaber</h2>
                <p>
                    <span class="placeholder-open">[OFFEN: Vollständiger Name / Firmenname]</span><br>
                    <span class="placeholder-open">[OFFEN: Straße und Hausnummer]</span><br>
                    <span class="placeholder-open">[OFFEN: PLZ, Ort, Österreich]</span>
                </p>

                <h2>Kontakt</h2>
                <p>
                    E-Mail: <span class="placeholder-open">[OFFEN: Echte Kontakt-E-Mail-Adresse]</span><br>
                    Telefon (falls erforderlich): <span class="placeholder-open">[OFFEN: Telefonnummer oder Hinweis, falls nicht erforderlich]</span>
                </p>

                <h2>Weitere Angaben (falls zutreffend)</h2>
                <p>
                    UID-Nummer / Firmenbuch / Gewerbebehörde: <span class="placeholder-open">[OFFEN: Ergänzen oder bei rein privatem Projekt prüfen]</span><br>
                    Grundlegende Richtung / Zweck: <span class="placeholder-open">[OFFEN: Kurze Zweckbeschreibung gemäß § 25 MedienG]</span>
                </p>

                <h2>KI- &amp; Lizenzhinweis</h2>
                <p>
                    Diese Website informiert über die frühe Beta von Web2Feed (AiApi). Bei der Entwicklung kam KI-Unterstützung zum Einsatz; im App-Betrieb wird der eigene Gemini-API-Key (BYOK) genutzt. Geplante Lizenz: MIT-Open-Source (nach Sicherheits-Bereinigung).
                </p>

                <h2>Haftung für externe Links</h2>
                <p>
                    Externe Links (z. B. Google AI Studio, Gemini API Terms &amp; Pricing) verweisen auf fremde Inhalte, auf deren Gestaltung wir keinen Einfluss haben.
                    <span class="placeholder-open">[OFFEN: Rechtstext vor öffentlicher Freigabe prüfen]</span>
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
                    <a href="<?= w2f_e($privacyUrl) ?>"><?= w2f_e($t['footer_privacy']) ?></a>
                </div>
            </div>
            <p class="footer-meta"><?= w2f_e($t['footer_no_trackers']) ?></p>
        </div>
    </footer>
</body>
</html>
