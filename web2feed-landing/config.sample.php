<?php
declare(strict_types=1);

/**
 * Web2Feed (AiApi) Landingpage — Beispiel-Konfiguration.
 *
 * Anleitung:
 * 1. Diese Datei als `config.php` kopieren (config.php steht in .gitignore!).
 * 2. Echte MySQL-Zugangsdaten von Magenta Plesk eintragen.
 * 3. `rate_limit_salt` durch einen langen Zufallswert ersetzen (min. 32 Zeichen).
 * 4. Double-Opt-In (`doi_enabled`) erst auf `true` setzen, wenn ein echter
 *    Mail-Versand (SMTP / Plesk-Mailbox) eingerichtet und getestet wurde.
 */

return [
    'app_env' => 'production',
    'site_url' => 'https://web2feed.mobilies.at',

    // MySQL / MariaDB Verbindung (Magenta Plesk)
    'db' => [
        'host' => 'localhost',
        'port' => 3306,
        'name' => 'CHANGE_ME_DB_NAME',
        'user' => 'CHANGE_ME_DB_USER',
        'pass' => 'CHANGE_ME_DB_PASS',
        'charset' => 'utf8mb4',
    ],

    // Geheimer Salt fuer den taeglichen SHA-256-Rate-Limit-Hash (keine Klartext-IP!)
    // PowerShell zum Erzeugen:
    // -join ((48..57)+(65..90)+(97..122) | Get-Random -Count 48 | ForEach-Object {[char]$_})
    'rate_limit_salt' => 'CHANGE_ME_TO_A_LONG_RANDOM_SALT_MIN_32_CHARS',
    'rate_limit_max_per_day' => 10,

    // Anonymer UTM-Seitenaufruf-Zaehler (ohne IP, ohne Cookies)
    'track_page_views' => true,

    // Double-Opt-In Flag:
    // false = direkte Beta-Anmeldung (Default; kein Fake-Mailversand).
    // true  = speichert doi_status='pending' + doi_token. Echter Mail-Versand
    //         muss vorher in submit.php / Mail-Adapter angebunden werden!
    'doi_enabled' => false,
    'mail_from' => '[OFFEN: noreply@mobilies.at]',

    // Nur auf true setzen, wenn die App hinter einem eigenen vertrauenswuerdigen Proxy laeuft.
    'trusted_proxy_headers' => false,
];
