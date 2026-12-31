<?php
declare(strict_types=1);

define('W2F_APP', true);

require_once __DIR__ . '/db.php';
require_once __DIR__ . '/i18n.php';

w2f_send_security_headers();

/**
 * Fuehrt einen PRG-Redirect (HTTP 303) zurueck auf index.php#beta-form aus.
 *
 * @param array{utm_source: string, utm_medium: string, utm_campaign: string} $utm
 */
function w2f_redirect_status(string $lang, string $status, array $utm = ['utm_source' => '', 'utm_medium' => '', 'utm_campaign' => '']): void
{
    $params = [
        'lang' => ($lang === 'en') ? 'en' : 'de',
        'status' => $status,
        'utm_source' => $utm['utm_source'],
        'utm_medium' => $utm['utm_medium'],
        'utm_campaign' => $utm['utm_campaign'],
    ];
    header('Location: ' . w2f_url('index.php', $params, 'beta-form'), true, 303);
    exit;
}

$method = strtoupper((string) ($_SERVER['REQUEST_METHOD'] ?? 'GET'));
$lang = w2f_detect_lang(isset($_POST['lang']) && is_string($_POST['lang']) ? $_POST['lang'] : null);
$utm = w2f_extract_utm($_POST);

if ($method !== 'POST') {
    w2f_redirect_status($lang, 'invalid_request', $utm);
}

w2f_start_session();

// 1) Konfiguration & Datenbank pruefen (kein Crash/Stacktrace)
$config = w2f_load_config();
if (!w2f_is_config_ready($config) || $config === null) {
    w2f_redirect_status($lang, 'config_missing', $utm);
}

$pdo = w2f_get_pdo($config);
if ($pdo === null) {
    w2f_redirect_status($lang, 'db_unavailable', $utm);
}

// 2) CSRF-Pruefung
$csrf = isset($_POST['csrf_token']) && is_string($_POST['csrf_token']) ? $_POST['csrf_token'] : '';
if (!w2f_verify_csrf_token($csrf)) {
    w2f_redirect_status($lang, 'csrf_invalid', $utm);
}

// 3) Honeypot-Pruefung (ausgefuelltes verstecktes Feld -> still abweisen)
$honeypot = isset($_POST['website_url']) && is_string($_POST['website_url']) ? trim($_POST['website_url']) : '';
if ($honeypot !== '') {
    w2f_redirect_status($lang, 'success', $utm);
}

// 4) Serverseitiges Rate-Limit (taeglicher SHA-256-Hash mit Salt, keine Klartext-IP!)
if (!w2f_check_rate_limit($pdo, $config, 'signup')) {
    w2f_redirect_status($lang, 'rate_limited', $utm);
}

// 5) Eingaben strikt validieren & bereinigen
$rawEmail = isset($_POST['email']) && is_string($_POST['email']) ? trim($_POST['email']) : '';
$email = strtolower($rawEmail);

$rawPlatform = isset($_POST['platform']) && is_string($_POST['platform']) ? strtolower(trim($_POST['platform'])) : 'both';
$platform = in_array($rawPlatform, ['android', 'windows', 'both'], true) ? $rawPlatform : 'both';

$firstSiteWish = w2f_clean_text($_POST['first_site_wish'] ?? '', 255);
$cloudInterest = (isset($_POST['cloud_interest']) && $_POST['cloud_interest'] === '1') ? 1 : 0;
$consentGiven = (isset($_POST['consent']) && $_POST['consent'] === '1');

// Sichere Formularwerte bei Validierungsfehlern zwischenspeichern
$oldInput = [
    'email' => substr($rawEmail, 0, 254),
    'platform' => $platform,
    'first_site_wish' => $firstSiteWish,
    'cloud_interest' => $cloudInterest,
];

if ($email === '' || strlen($email) > 254 || filter_var($email, FILTER_VALIDATE_EMAIL) === false) {
    $_SESSION['w2f_old'] = $oldInput;
    w2f_redirect_status($lang, 'invalid_email', $utm);
}

if (!$consentGiven) {
    $_SESSION['w2f_old'] = $oldInput;
    w2f_redirect_status($lang, 'missing_consent', $utm);
}

// 6) Double-Opt-In Flag (Default: false — KEIN Fake-Mailversand!)
$doiEnabled = !empty($config['doi_enabled']);
$doiStatus = $doiEnabled ? 'pending' : 'not_required';
$doiToken = $doiEnabled ? bin2hex(random_bytes(32)) : null;

$unsubscribeToken = bin2hex(random_bytes(32));

try {
    $stmt = $pdo->prepare(
        'INSERT INTO `signups` (
            `email`,
            `platform`,
            `first_site_wish`,
            `cloud_interest`,
            `lang`,
            `utm_source`,
            `utm_medium`,
            `utm_campaign`,
            `consent_at`,
            `unsubscribe_token`,
            `doi_status`,
            `doi_token`
        ) VALUES (
            :email,
            :platform,
            :first_site_wish,
            :cloud_interest,
            :lang,
            :utm_source,
            :utm_medium,
            :utm_campaign,
            UTC_TIMESTAMP(),
            :unsubscribe_token,
            :doi_status,
            :doi_token
        )'
    );

    $stmt->execute([
        ':email' => $email,
        ':platform' => $platform,
        ':first_site_wish' => $firstSiteWish !== '' ? $firstSiteWish : null,
        ':cloud_interest' => $cloudInterest,
        ':lang' => $lang,
        ':utm_source' => $utm['utm_source'] !== '' ? $utm['utm_source'] : null,
        ':utm_medium' => $utm['utm_medium'] !== '' ? $utm['utm_medium'] : null,
        ':utm_campaign' => $utm['utm_campaign'] !== '' ? $utm['utm_campaign'] : null,
        ':unsubscribe_token' => $unsubscribeToken,
        ':doi_status' => $doiStatus,
        ':doi_token' => $doiToken,
    ]);
} catch (PDOException $e) {
    // 23000 / 1062 = UNIQUE Constraint (E-Mail bereits vorhanden)
    $sqlState = (string) $e->getCode();
    $driverCode = (int) ($e->errorInfo[1] ?? 0);
    if ($sqlState === '23000' || $driverCode === 1062) {
        w2f_rotate_csrf_token();
        w2f_redirect_status($lang, 'already_registered', $utm);
    }

    error_log('[Web2Feed] Signup insert failed: ' . $e->getMessage());
    w2f_redirect_status($lang, 'error_generic', $utm);
} catch (Throwable $e) {
    error_log('[Web2Feed] Unexpected signup error: ' . $e->getMessage());
    w2f_redirect_status($lang, 'error_generic', $utm);
}

w2f_rotate_csrf_token();

if ($doiEnabled) {
    // Hinweis: Echten Mailversand (SMTP/Plesk-Mailbox) vor Aktivierung von doi_enabled anbinden.
    // Hier wird bewusst KEIN Fake-Mailversand simuliert.
    w2f_redirect_status($lang, 'doi_pending_setup', $utm);
}

w2f_redirect_status($lang, 'success', $utm);
