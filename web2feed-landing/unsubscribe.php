<?php
declare(strict_types=1);

define('W2F_APP', true);

require_once __DIR__ . '/db.php';
require_once __DIR__ . '/i18n.php';

w2f_send_security_headers();
w2f_start_session();

$lang = w2f_detect_lang(isset($_POST['lang']) && is_string($_POST['lang']) ? $_POST['lang'] : null);
$t = w2f_t($lang);

$config = w2f_load_config();
$configReady = w2f_is_config_ready($config);
$pdo = ($configReady && $config !== null) ? w2f_get_pdo($config) : null;

$method = strtoupper((string) ($_SERVER['REQUEST_METHOD'] ?? 'GET'));
$tokenSource = $method === 'POST' ? ($_POST['token'] ?? '') : ($_GET['token'] ?? '');
$token = is_string($tokenSource) ? strtolower(trim($tokenSource)) : '';
$tokenValidFormat = (preg_match('/^[a-f0-9]{64}$/', $token) === 1);

$state = 'invalid'; // 'confirm' | 'done' | 'invalid' | 'csrf_error' | 'db_error'
$csrfToken = w2f_get_csrf_token();

if ($pdo === null) {
    $state = 'db_error';
} elseif (!$tokenValidFormat) {
    $state = 'invalid';
} elseif ($method === 'POST') {
    $csrf = isset($_POST['csrf_token']) && is_string($_POST['csrf_token']) ? $_POST['csrf_token'] : '';
    if (!w2f_verify_csrf_token($csrf)) {
        $state = 'csrf_error';
    } else {
        try {
            $del = $pdo->prepare('DELETE FROM `signups` WHERE `unsubscribe_token` = :token LIMIT 1');
            $del->execute([':token' => $token]);
            w2f_rotate_csrf_token();
            $state = ($del->rowCount() > 0) ? 'done' : 'invalid';
        } catch (Throwable $e) {
            error_log('[Web2Feed] Unsubscribe delete failed: ' . $e->getMessage());
            $state = 'db_error';
        }
    }
} else {
    // 2-Schritt-Bestaetigung auf GET (schuetzt vor automatischen Mail-Link-Scannern)
    try {
        $stmt = $pdo->prepare('SELECT `id` FROM `signups` WHERE `unsubscribe_token` = :token LIMIT 1');
        $stmt->execute([':token' => $token]);
        $state = ($stmt->fetchColumn() !== false) ? 'confirm' : 'invalid';
    } catch (Throwable $e) {
        error_log('[Web2Feed] Unsubscribe lookup failed: ' . $e->getMessage());
        $state = 'db_error';
    }
}

$homeUrl = w2f_url('index.php', ['lang' => $lang]);
$impressumUrl = w2f_url('impressum.php', ['lang' => $lang]);
$privacyUrl = w2f_url('datenschutz.php', ['lang' => $lang]);
?>
<!DOCTYPE html>
<html lang="<?= w2f_e($t['html_lang']) ?>">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <meta name="robots" content="noindex, nofollow">
    <title><?= w2f_e($t['unsub_title']) ?> — Web2Feed</title>
    <link rel="stylesheet" href="assets/style.css">
</head>
<body>
    <header class="site-header">
        <div class="container header-inner">
            <a class="brand" href="<?= w2f_e($homeUrl) ?>">
                <span>Web2Feed <small>(AiApi)</small></span>
            </a>
            <nav class="header-nav">
                <a href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['unsub_back']) ?></a>
            </nav>
        </div>
    </header>

    <main class="section">
        <div class="container legal-article">
            <h1><?= w2f_e($t['unsub_title']) ?></h1>

            <?php if ($state === 'confirm'): ?>
                <div class="card">
                    <p><?= w2f_e($t['unsub_confirm_intro']) ?></p>
                    <form action="unsubscribe.php" method="post">
                        <input type="hidden" name="csrf_token" value="<?= w2f_e($csrfToken) ?>">
                        <input type="hidden" name="token" value="<?= w2f_e($token) ?>">
                        <input type="hidden" name="lang" value="<?= w2f_e($lang) ?>">
                        <p>
                            <button class="btn btn-primary" type="submit"><?= w2f_e($t['unsub_confirm_btn']) ?></button>
                            <a class="btn btn-secondary" href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['unsub_back']) ?></a>
                        </p>
                    </form>
                </div>
            <?php elseif ($state === 'done'): ?>
                <div class="banner banner-ok" role="status"><?= w2f_e($t['unsub_done']) ?></div>
            <?php elseif ($state === 'csrf_error'): ?>
                <div class="banner banner-err" role="alert"><?= w2f_e($t['unsub_csrf_error']) ?></div>
            <?php elseif ($state === 'db_error'): ?>
                <div class="banner banner-warn" role="alert"><?= w2f_e($t['unsub_db_error']) ?></div>
            <?php else: ?>
                <div class="banner banner-info" role="alert"><?= w2f_e($t['unsub_not_found']) ?></div>
            <?php endif; ?>

            <p><a href="<?= w2f_e($homeUrl) ?>"><?= w2f_e($t['unsub_back']) ?></a></p>
        </div>
    </main>

    <footer class="site-footer">
        <div class="container">
            <div class="footer-inner">
                <span><?= w2f_e($t['footer_tagline']) ?></span>
                <div class="footer-links">
                    <a href="<?= w2f_e($impressumUrl) ?>"><?= w2f_e($t['footer_impressum']) ?></a>
                    <a href="<?= w2f_e($privacyUrl) ?>"><?= w2f_e($t['footer_privacy']) ?></a>
                </div>
            </div>
        </div>
    </footer>
</body>
</html>
