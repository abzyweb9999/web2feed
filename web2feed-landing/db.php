<?php
declare(strict_types=1);

/**
 * Web2Feed (AiApi) — Zentrale Hilfsfunktionen (Config, PDO, Security, CSRF, Rate-Limit, UTM).
 * Alle Ausgaben werden strikt escaped; keine Klartext-IPs, keine Stacktraces im Browser.
 */

if (!defined('W2F_APP')) {
    http_response_code(403);
    exit('Forbidden');
}

/**
 * Laedt config.php, falls vorhanden und gueltig. Gibt null zurueck statt abzustuerzen.
 *
 * @return array<string, mixed>|null
 */
function w2f_load_config(): ?array
{
    $configPath = __DIR__ . '/config.php';
    if (!is_file($configPath) || !is_readable($configPath)) {
        return null;
    }

    $config = require $configPath;
    if (!is_array($config)) {
        return null;
    }

    return $config;
}

/**
 * Prueft, ob DB-Werte und Rate-Limit-Salt wirklich konfiguriert wurden (keine Platzhalter).
 *
 * @param array<string, mixed>|null $config
 */
function w2f_is_config_ready(?array $config): bool
{
    if ($config === null) {
        return false;
    }

    $db = $config['db'] ?? null;
    if (!is_array($db)) {
        return false;
    }

    $required = ['host', 'name', 'user', 'pass'];
    foreach ($required as $key) {
        $value = $db[$key] ?? '';
        if (!is_string($value) || $value === '' || str_starts_with($value, 'CHANGE_ME') || str_starts_with($value, '[OFFEN')) {
            return false;
        }
    }

    $salt = $config['rate_limit_salt'] ?? '';
    if (!is_string($salt) || strlen($salt) < 16 || str_starts_with($salt, 'CHANGE_ME')) {
        return false;
    }

    return true;
}

/**
 * Stellt eine PDO-Verbindung her oder gibt null zurueck (Fehler nur ins Server-Log).
 *
 * @param array<string, mixed> $config
 */
function w2f_get_pdo(array $config): ?PDO
{
    static $pdo = null;
    static $attempted = false;

    if ($attempted) {
        return $pdo;
    }
    $attempted = true;

    $db = $config['db'] ?? [];
    if (!is_array($db)) {
        return null;
    }

    $host = (string) ($db['host'] ?? 'localhost');
    $port = (int) ($db['port'] ?? 3306);
    $name = (string) ($db['name'] ?? '');
    $user = (string) ($db['user'] ?? '');
    $pass = (string) ($db['pass'] ?? '');
    $charset = (string) ($db['charset'] ?? 'utf8mb4');

    $dsn = sprintf('mysql:host=%s;port=%d;dbname=%s;charset=%s', $host, $port, $name, $charset);

    try {
        $pdo = new PDO($dsn, $user, $pass, [
            PDO::ATTR_ERRMODE => PDO::ERRMODE_EXCEPTION,
            PDO::ATTR_DEFAULT_FETCH_MODE => PDO::FETCH_ASSOC,
            PDO::ATTR_EMULATE_PREPARES => false,
            PDO::ATTR_TIMEOUT => 5,
        ]);
    } catch (Throwable $e) {
        error_log('[Web2Feed] DB connection failed: ' . $e->getMessage());
        $pdo = null;
    }

    return $pdo;
}

/**
 * Erkennt HTTPS zuverlaessig (standardmaessig ohne ungepruefte Proxy-Header).
 */
function w2f_is_https(): bool
{
    if (!empty($_SERVER['HTTPS']) && strtolower((string) $_SERVER['HTTPS']) !== 'off') {
        return true;
    }
    if (isset($_SERVER['SERVER_PORT']) && (int) $_SERVER['SERVER_PORT'] === 443) {
        return true;
    }
    return false;
}

/**
 * Sendet Sicherheits-Header direkt aus PHP (zusaetzlich zu .htaccess).
 */
function w2f_send_security_headers(): void
{
    if (headers_sent()) {
        return;
    }

    header('Content-Type: text/html; charset=UTF-8');
    header('X-Content-Type-Options: nosniff');
    header('X-Frame-Options: DENY');
    header('Referrer-Policy: strict-origin-when-cross-origin');
    header('Permissions-Policy: geolocation=(), microphone=(), camera=()');
    header(
        "Content-Security-Policy: default-src 'self'; script-src 'self'; style-src 'self'; "
        . "img-src 'self' data:; font-src 'self'; connect-src 'self'; form-action 'self'; "
        . "frame-ancestors 'none'; base-uri 'self';"
    );
}

/**
 * Startet eine gehaertete PHP-Session (technisch notwendig fuer CSRF-Schutz).
 */
function w2f_start_session(): void
{
    if (session_status() === PHP_SESSION_ACTIVE) {
        return;
    }

    ini_set('session.use_strict_mode', '1');
    ini_set('session.use_only_cookies', '1');

    session_set_cookie_params([
        'lifetime' => 0,
        'path' => '/',
        'domain' => '',
        'secure' => w2f_is_https(),
        'httponly' => true,
        'samesite' => 'Lax',
    ]);

    session_name('w2f_sid');
    session_start();
}

/**
 * Liefert das aktuelle Session-CSRF-Token (erstellt es bei Bedarf).
 */
function w2f_get_csrf_token(): string
{
    w2f_start_session();
    if (empty($_SESSION['w2f_csrf']) || !is_string($_SESSION['w2f_csrf'])) {
        $_SESSION['w2f_csrf'] = bin2hex(random_bytes(32));
    }

    return $_SESSION['w2f_csrf'];
}

/**
 * Rotiert das CSRF-Token nach erfolgreichem Formular-Absenden.
 */
function w2f_rotate_csrf_token(): void
{
    w2f_start_session();
    $_SESSION['w2f_csrf'] = bin2hex(random_bytes(32));
}

/**
 * Prueft das uebergebene CSRF-Token zeitkonstant.
 */
function w2f_verify_csrf_token(?string $token): bool
{
    w2f_start_session();
    $expected = $_SESSION['w2f_csrf'] ?? '';
    if (!is_string($expected) || $expected === '' || !is_string($token) || $token === '') {
        return false;
    }

    return hash_equals($expected, $token);
}

/**
 * Bereinigt einen UTM-Parameter (nur [a-z0-9_-], max. 64 Zeichen).
 */
function w2f_clean_utm_value(mixed $raw): string
{
    if (!is_string($raw)) {
        return '';
    }
    $clean = strtolower(trim($raw));
    $clean = (string) preg_replace('/[^a-z0-9_-]/', '', $clean);

    return substr($clean, 0, 64);
}

/**
 * Liest UTM-Parameter aus GET oder POST (whitelisted, gekuerzt).
 *
 * @param array<string, mixed> $source
 * @return array{utm_source: string, utm_medium: string, utm_campaign: string}
 */
function w2f_extract_utm(array $source): array
{
    return [
        'utm_source' => w2f_clean_utm_value($source['utm_source'] ?? ''),
        'utm_medium' => w2f_clean_utm_value($source['utm_medium'] ?? ''),
        'utm_campaign' => w2f_clean_utm_value($source['utm_campaign'] ?? ''),
    ];
}

/**
 * Zaehlt Seitenaufrufe anonymisiert je Tag/Sprache/UTM (keine IP, keine Cookies).
 *
 * @param array{utm_source: string, utm_medium: string, utm_campaign: string} $utm
 * @param array<string, mixed> $config
 */
function w2f_record_page_view(?PDO $pdo, string $lang, array $utm, array $config): void
{
    if ($pdo === null || empty($config['track_page_views'])) {
        return;
    }

    $method = strtoupper((string) ($_SERVER['REQUEST_METHOD'] ?? 'GET'));
    if ($method !== 'GET') {
        return;
    }

    // Einfache Filterung offensichtlicher Bots, ohne IP/UA zu speichern
    $ua = strtolower((string) ($_SERVER['HTTP_USER_AGENT'] ?? ''));
    if ($ua !== '' && preg_match('/bot|crawl|spider|slurp|lighthouse|uptimerobot|pingdom/', $ua) === 1) {
        return;
    }

    $safeLang = ($lang === 'en') ? 'en' : 'de';
    $source = $utm['utm_source'] !== '' ? $utm['utm_source'] : 'direct';
    $medium = $utm['utm_medium'] !== '' ? $utm['utm_medium'] : 'none';
    $campaign = $utm['utm_campaign'] !== '' ? $utm['utm_campaign'] : 'none';

    try {
        $stmt = $pdo->prepare(
            'INSERT INTO `page_views` (`view_date`, `lang`, `utm_source`, `utm_medium`, `utm_campaign`, `hits`)
             VALUES (CURDATE(), :lang, :utm_source, :utm_medium, :utm_campaign, 1)
             ON DUPLICATE KEY UPDATE `hits` = `hits` + 1'
        );
        $stmt->execute([
            ':lang' => $safeLang,
            ':utm_source' => $source,
            ':utm_medium' => $medium,
            ':utm_campaign' => $campaign,
        ]);
    } catch (Throwable $e) {
        error_log('[Web2Feed] Failed to record page view: ' . $e->getMessage());
    }
}

/**
 * Erzeugt einen taeglich rotierenden SHA-256-Hash der Client-IP (ohne Klartext-Speicherung).
 *
 * @param array<string, mixed> $config
 */
function w2f_hash_ip_for_day(array $config): string
{
    $salt = (string) ($config['rate_limit_salt'] ?? '');
    $ip = (string) ($_SERVER['REMOTE_ADDR'] ?? 'unknown');

    if (!empty($config['trusted_proxy_headers']) && !empty($_SERVER['HTTP_X_FORWARDED_FOR'])) {
        $parts = explode(',', (string) $_SERVER['HTTP_X_FORWARDED_FOR']);
        $candidate = trim($parts[0]);
        if (filter_var($candidate, FILTER_VALIDATE_IP) !== false) {
            $ip = $candidate;
        }
    }

    return hash('sha256', $salt . '|' . gmdate('Y-m-d') . '|' . $ip);
}

/**
 * Prueft und erhoeht das taegliche Rate-Limit atomar in MySQL.
 * Gibt true zurueck, wenn der Request erlaubt ist, sonst false.
 *
 * @param array<string, mixed> $config
 */
function w2f_check_rate_limit(PDO $pdo, array $config, string $action = 'signup'): bool
{
    $maxPerDay = max(1, (int) ($config['rate_limit_max_per_day'] ?? 10));
    $ipDayHash = w2f_hash_ip_for_day($config);
    $safeAction = substr((string) preg_replace('/[^a-z0-9_-]/', '', strtolower($action)), 0, 32);

    try {
        // Alte Rate-Limit-Hashes (> 2 Tage) direkt mit bereinigen
        $pdo->exec('DELETE FROM `rate_limits` WHERE `window_date` < (CURDATE() - INTERVAL 2 DAY)');

        $upsert = $pdo->prepare(
            'INSERT INTO `rate_limits` (`ip_day_hash`, `action`, `window_date`, `attempts`, `last_attempt_at`)
             VALUES (:hash, :action, CURDATE(), 1, CURRENT_TIMESTAMP)
             ON DUPLICATE KEY UPDATE `attempts` = `attempts` + 1, `last_attempt_at` = CURRENT_TIMESTAMP'
        );
        $upsert->execute([
            ':hash' => $ipDayHash,
            ':action' => $safeAction,
        ]);

        $select = $pdo->prepare(
            'SELECT `attempts` FROM `rate_limits`
             WHERE `ip_day_hash` = :hash AND `action` = :action AND `window_date` = CURDATE()
             LIMIT 1'
        );
        $select->execute([
            ':hash' => $ipDayHash,
            ':action' => $safeAction,
        ]);

        $attempts = (int) ($select->fetchColumn() ?: 0);
        return $attempts > 0 && $attempts <= $maxPerDay;
    } catch (Throwable $e) {
        error_log('[Web2Feed] Rate limit check failed: ' . $e->getMessage());
        return false;
    }
}

/**
 * Sicheres HTML-Escaping fuer UTF-8-Ausgaben.
 */
function w2f_e(string $value): string
{
    return htmlspecialchars($value, ENT_QUOTES | ENT_SUBSTITUTE, 'UTF-8');
}

/**
 * Baut eine saubere relative URL mit optionalen Query-Parametern und Anker.
 *
 * @param array<string, string> $params
 */
function w2f_url(string $path, array $params = [], string $fragment = ''): string
{
    $filtered = array_filter($params, static fn (string $v): bool => $v !== '');
    $query = $filtered !== [] ? ('?' . http_build_query($filtered, '', '&', PHP_QUERY_RFC3986)) : '';
    $hash = $fragment !== '' ? ('#' . rawurlencode($fragment)) : '';

    return $path . $query . $hash;
}

/**
 * Entfernt Steuerzeichen und kuerzt einen einzeiligen Freitext sicher auf UTF-8-Zeichenlimit.
 */
function w2f_clean_text(mixed $raw, int $maxLength = 255): string
{
    if (!is_string($raw)) {
        return '';
    }
    $clean = trim((string) preg_replace('/[\x00-\x1F\x7F]+/u', ' ', $raw));
    if (function_exists('mb_substr')) {
        return mb_substr($clean, 0, $maxLength, 'UTF-8');
    }

    return substr($clean, 0, $maxLength);
}
