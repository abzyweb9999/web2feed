<?php
declare(strict_types=1);

define('W2F_APP', true);

require_once __DIR__ . '/db.php';
require_once __DIR__ . '/i18n.php';

w2f_send_security_headers();

$lang = w2f_detect_lang();
$t = w2f_t($lang);

$config = w2f_load_config();
$configReady = w2f_is_config_ready($config);
$pdo = ($configReady && $config !== null) ? w2f_get_pdo($config) : null;
$dbReady = ($pdo !== null);

$utm = w2f_extract_utm($_GET);

if ($dbReady && $config !== null) {
    w2f_record_page_view($pdo, $lang, $utm, $config);
}

w2f_start_session();
$csrfToken = w2f_get_csrf_token();

// Flash-Werte bei Validierungsfehler (nur sichere Felder, niemals rohe HTML-Ausgabe)
$old = [
    'email' => '',
    'platform' => 'both',
    'first_site_wish' => '',
    'cloud_interest' => 0,
];
if (isset($_SESSION['w2f_old']) && is_array($_SESSION['w2f_old'])) {
    $old['email'] = is_string($_SESSION['w2f_old']['email'] ?? null) ? $_SESSION['w2f_old']['email'] : '';
    $plat = $_SESSION['w2f_old']['platform'] ?? 'both';
    $old['platform'] = in_array($plat, ['android', 'windows', 'both'], true) ? $plat : 'both';
    $old['first_site_wish'] = is_string($_SESSION['w2f_old']['first_site_wish'] ?? null) ? $_SESSION['w2f_old']['first_site_wish'] : '';
    $old['cloud_interest'] = !empty($_SESSION['w2f_old']['cloud_interest']) ? 1 : 0;
    unset($_SESSION['w2f_old']);
}

// Erlaubte Status-Codes per Whitelist (kein Reflected XSS moeglich)
$statusMap = [
    'success' => ['class' => 'banner-ok', 'key' => 'status_success'],
    'doi_pending_setup' => ['class' => 'banner-info', 'key' => 'status_doi_pending_setup'],
    'already_registered' => ['class' => 'banner-info', 'key' => 'status_already_registered'],
    'invalid_email' => ['class' => 'banner-err', 'key' => 'status_invalid_email'],
    'missing_consent' => ['class' => 'banner-err', 'key' => 'status_missing_consent'],
    'rate_limited' => ['class' => 'banner-err', 'key' => 'status_rate_limited'],
    'csrf_invalid' => ['class' => 'banner-err', 'key' => 'status_csrf_invalid'],
    'config_missing' => ['class' => 'banner-warn', 'key' => 'status_config_missing'],
    'db_unavailable' => ['class' => 'banner-warn', 'key' => 'status_db_unavailable'],
    'invalid_request' => ['class' => 'banner-err', 'key' => 'status_invalid_request'],
    'error_generic' => ['class' => 'banner-err', 'key' => 'status_error_generic'],
];

$rawStatus = isset($_GET['status']) && is_string($_GET['status']) ? $_GET['status'] : '';
$activeStatus = $statusMap[$rawStatus] ?? null;

$langParamsBase = [
    'utm_source' => $utm['utm_source'],
    'utm_medium' => $utm['utm_medium'],
    'utm_campaign' => $utm['utm_campaign'],
];
$deUrl = w2f_url('index.php', array_merge(['lang' => 'de'], $langParamsBase));
$enUrl = w2f_url('index.php', array_merge(['lang' => 'en'], $langParamsBase));
$impressumUrl = w2f_url('impressum.php', ['lang' => $lang]);
$privacyUrl = w2f_url('datenschutz.php', ['lang' => $lang]);

$repoUrl = 'https://github.com/abzyweb9999/web2feed';
$releaseUrl = 'https://github.com/abzyweb9999/web2feed/releases/tag/v0.1.0-beta';
$siteUrlDe = 'https://web2feed.mobilies.at/';
$siteUrlEn = 'https://web2feed.mobilies.at/?lang=en';
$canonicalUrl = ($lang === 'en') ? $siteUrlEn : $siteUrlDe;
$ogImageUrl = 'https://web2feed.mobilies.at/assets/screenshots/dashboard-61-items.png';

$jsonLdData = [
    '@context' => 'https://schema.org',
    '@type' => 'SoftwareApplication',
    'name' => 'Web2Feed (AiApi)',
    'applicationCategory' => 'UtilitiesApplication',
    'operatingSystem' => 'Android, Windows',
    'softwareVersion' => '0.1.0-beta',
    'license' => 'https://opensource.org/licenses/MIT',
    'description' => $t['meta_desc'],
    'inLanguage' => $t['html_lang'],
    'url' => $canonicalUrl,
    'downloadUrl' => $releaseUrl,
    'codeRepository' => $repoUrl,
    'screenshot' => [
        'https://web2feed.mobilies.at/assets/screenshots/add-source-natural-language.png',
        'https://web2feed.mobilies.at/assets/screenshots/feed-and-rss-export.png',
        'https://web2feed.mobilies.at/assets/screenshots/dashboard-61-items.png',
    ],
    'offers' => [
        '@type' => 'Offer',
        'price' => '0',
        'priceCurrency' => 'EUR',
    ],
];
$jsonLd = json_encode($jsonLdData, JSON_UNESCAPED_SLASHES | JSON_UNESCAPED_UNICODE | JSON_HEX_TAG);
?>
<!DOCTYPE html>
<html lang="<?= w2f_e($t['html_lang']) ?>">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title><?= w2f_e($t['page_title']) ?></title>
    <meta name="description" content="<?= w2f_e($t['meta_desc']) ?>">
    <meta name="referrer" content="strict-origin-when-cross-origin">
    <link rel="canonical" href="<?= w2f_e($canonicalUrl) ?>">
    <link rel="alternate" hreflang="de" href="<?= w2f_e($siteUrlDe) ?>">
    <link rel="alternate" hreflang="en" href="<?= w2f_e($siteUrlEn) ?>">
    <link rel="alternate" hreflang="x-default" href="<?= w2f_e($siteUrlDe) ?>">
    <meta property="og:type" content="website">
    <meta property="og:title" content="<?= w2f_e($t['page_title']) ?>">
    <meta property="og:description" content="<?= w2f_e($t['meta_desc']) ?>">
    <meta property="og:url" content="<?= w2f_e($canonicalUrl) ?>">
    <meta property="og:image" content="<?= w2f_e($ogImageUrl) ?>">
    <meta property="og:image:width" content="1080">
    <meta property="og:image:height" content="2400">
    <meta property="og:locale" content="<?= $lang === 'en' ? 'en_US' : 'de_AT' ?>">
    <meta name="twitter:card" content="summary_large_image">
    <meta name="twitter:title" content="<?= w2f_e($t['page_title']) ?>">
    <meta name="twitter:description" content="<?= w2f_e($t['meta_desc']) ?>">
    <meta name="twitter:image" content="<?= w2f_e($ogImageUrl) ?>">
    <?php if (is_string($jsonLd)): ?>
    <script type="application/ld+json"><?= $jsonLd ?></script>
    <?php endif; ?>
    <link rel="stylesheet" href="assets/style.css">
</head>
<body>
    <a class="skip-link" href="#main"><?= w2f_e($t['nav_beta']) ?></a>

    <header class="site-header">
        <div class="container header-inner">
            <a class="brand" href="<?= w2f_e(w2f_url('index.php', array_merge(['lang' => $lang], $langParamsBase))) ?>">
                <span class="brand-mark" aria-hidden="true">
                    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round">
                        <path d="M4 11a9 9 0 0 1 9 9"></path>
                        <path d="M4 4a16 16 0 0 1 16 16"></path>
                        <circle cx="5" cy="19" r="1.5" fill="currentColor"></circle>
                    </svg>
                </span>
                <span>Web2Feed <small>(AiApi)</small></span>
            </a>

            <nav class="header-nav" aria-label="Navigation">
                <a href="#use-cases"><?= w2f_e($t['nav_usecases']) ?></a>
                <a href="#screenshots"><?= w2f_e($t['nav_screenshots']) ?></a>
                <a href="#diff"><?= w2f_e($t['nav_diff']) ?></a>
                <a href="#byok-guide"><?= w2f_e($t['nav_byok']) ?></a>
                <a href="#beta-form"><?= w2f_e($t['nav_beta']) ?></a>
                <div class="lang-switch" role="group" aria-label="<?= w2f_e($t['nav_lang_label']) ?>">
                    <a href="<?= w2f_e($deUrl) ?>" hreflang="de" class="<?= $lang === 'de' ? 'active' : '' ?>">DE</a>
                    <a href="<?= w2f_e($enUrl) ?>" hreflang="en" class="<?= $lang === 'en' ? 'active' : '' ?>">EN</a>
                </div>
            </nav>
        </div>
    </header>

    <main id="main">
        <?php if (!$configReady || !$dbReady): ?>
            <div class="container">
                <div class="banner banner-warn" role="status">
                    <strong><?= w2f_e($t['setup_banner_title']) ?></strong>
                    <?= w2f_e($t['setup_banner_body']) ?>
                </div>
            </div>
        <?php endif; ?>

        <!-- Hero -->
        <section class="hero">
            <div class="container">
                <span class="eyebrow"><?= w2f_e($t['hero_eyebrow']) ?></span>
                <h1><?= w2f_e($t['hero_headline']) ?></h1>
                <p class="hero-sub"><?= w2f_e($t['hero_subline']) ?></p>

                <ul class="trust-row">
                    <li><?= w2f_e($t['trust_1']) ?></li>
                    <li><?= w2f_e($t['trust_2']) ?></li>
                    <li><?= w2f_e($t['trust_3']) ?></li>
                    <li><?= w2f_e($t['trust_4']) ?></li>
                </ul>

                <div class="cta-row">
                    <a class="btn btn-primary" href="<?= w2f_e($releaseUrl) ?>" target="_blank" rel="noopener"><?= w2f_e($t['cta_download']) ?></a>
                    <a class="btn btn-secondary" href="#beta-form"><?= w2f_e($t['cta_waitlist']) ?></a>
                </div>
                <p class="demo-note">
                    <?= w2f_e($t['hero_meta_builds']) ?> ·
                    <a href="<?= w2f_e($repoUrl) ?>" target="_blank" rel="noopener"><?= w2f_e($t['hero_meta_source']) ?></a> ·
                    <a href="#screenshots"><?= w2f_e($t['hero_meta_shots']) ?></a>
                </p>
            </div>
        </section>

        <!-- Use Cases -->
        <section id="use-cases" class="section section-alt">
            <div class="container">
                <div class="section-head">
                    <h2><?= w2f_e($t['usecases_title']) ?></h2>
                    <p><?= w2f_e($t['usecases_subtitle']) ?></p>
                </div>

                <div class="grid-3">
                    <article class="card">
                        <h3><?= w2f_e($t['uc1_title']) ?></h3>
                        <p><?= w2f_e($t['uc1_body']) ?></p>
                    </article>
                    <article class="card">
                        <h3><?= w2f_e($t['uc2_title']) ?></h3>
                        <p><?= w2f_e($t['uc2_body']) ?></p>
                    </article>
                    <article class="card">
                        <h3><?= w2f_e($t['uc3_title']) ?></h3>
                        <p><?= w2f_e($t['uc3_body']) ?></p>
                    </article>
                </div>
            </div>
        </section>

        <!-- Real App Screenshots -->
        <section id="screenshots" class="section">
            <div class="container">
                <div class="section-head">
                    <h2><?= w2f_e($t['shots_title']) ?></h2>
                    <p><?= w2f_e($t['shots_subtitle']) ?></p>
                </div>

                <div class="screenshots-grid">
                    <figure class="screenshot-card">
                        <img
                            src="assets/screenshots/add-source-natural-language.png"
                            alt="<?= w2f_e($t['shot1_alt']) ?>"
                            width="1080"
                            height="2400"
                            loading="lazy"
                            decoding="async"
                        >
                        <figcaption>
                            <strong><?= w2f_e($t['shot1_title']) ?></strong>
                            <span><?= w2f_e($t['shot1_caption']) ?></span>
                        </figcaption>
                    </figure>

                    <figure class="screenshot-card">
                        <img
                            src="assets/screenshots/feed-and-rss-export.png"
                            alt="<?= w2f_e($t['shot2_alt']) ?>"
                            width="1080"
                            height="2400"
                            loading="lazy"
                            decoding="async"
                        >
                        <figcaption>
                            <strong><?= w2f_e($t['shot2_title']) ?></strong>
                            <span><?= w2f_e($t['shot2_caption']) ?></span>
                        </figcaption>
                    </figure>

                    <figure class="screenshot-card">
                        <img
                            src="assets/screenshots/dashboard-61-items.png"
                            alt="<?= w2f_e($t['shot3_alt']) ?>"
                            width="1080"
                            height="2400"
                            loading="lazy"
                            decoding="async"
                        >
                        <figcaption>
                            <strong><?= w2f_e($t['shot3_title']) ?></strong>
                            <span><?= w2f_e($t['shot3_caption']) ?></span>
                        </figcaption>
                    </figure>
                </div>
            </div>
        </section>

        <!-- Before / After Diff -->
        <section id="diff" class="section section-alt">
            <div class="container">
                <div class="section-head">
                    <span class="sample-badge"><?= w2f_e($t['diff_badge']) ?></span>
                    <h2><?= w2f_e($t['diff_title']) ?></h2>
                    <p><?= w2f_e($t['diff_subtitle']) ?></p>
                </div>

                <div class="diff-grid">
                    <div class="diff-pane">
                        <div class="diff-pane-header"><?= w2f_e($t['diff_before_label']) ?></div>
                        <pre class="diff-code"><span class="diff-line"><?= w2f_e($t['diff_before_line1']) ?></span><span class="diff-line diff-del"><?= w2f_e($t['diff_before_line2']) ?></span><span class="diff-line diff-del"><?= w2f_e($t['diff_before_line3']) ?></span></pre>
                    </div>
                    <div class="diff-pane">
                        <div class="diff-pane-header"><?= w2f_e($t['diff_after_label']) ?></div>
                        <pre class="diff-code"><span class="diff-line"><?= w2f_e($t['diff_after_line1']) ?></span><span class="diff-line diff-add"><?= w2f_e($t['diff_after_line2']) ?></span><span class="diff-line diff-add"><?= w2f_e($t['diff_after_line3']) ?></span></pre>
                    </div>
                </div>
            </div>
        </section>

        <!-- Transparent BYOK & Honest Limits -->
        <section class="section">
            <div class="container">
                <div class="section-head">
                    <h2><?= w2f_e($t['model_title']) ?></h2>
                </div>

                <div class="grid-2">
                    <article class="card">
                        <h3><?= w2f_e($t['byok_card_title']) ?></h3>
                        <p><?= w2f_e($t['byok_card_body']) ?></p>
                        <ul class="clean-list">
                            <li><?= w2f_e($t['byok_card_point1']) ?></li>
                            <li><?= w2f_e($t['byok_card_point2']) ?></li>
                            <li><?= w2f_e($t['byok_card_point3']) ?></li>
                        </ul>
                    </article>

                    <article class="card card-limits">
                        <h3><?= w2f_e($t['limits_card_title']) ?></h3>
                        <ul class="clean-list">
                            <li><?= w2f_e($t['limits_card_point1']) ?></li>
                            <li><?= w2f_e($t['limits_card_point2']) ?></li>
                            <li><?= w2f_e($t['limits_card_point3']) ?></li>
                            <li><?= w2f_e($t['limits_card_point4']) ?></li>
                        </ul>
                    </article>
                </div>

                <div class="transparency-box">
                    <h3><?= w2f_e($t['transparency_title']) ?></h3>
                    <p><?= w2f_e($t['transparency_ai']) ?></p>
                    <p><strong><?= w2f_e($t['transparency_oss']) ?></strong></p>
                    <p class="transparency-links">
                        <a href="<?= w2f_e($releaseUrl) ?>" target="_blank" rel="noopener"><?= w2f_e($t['transparency_release_link']) ?></a>
                        <span aria-hidden="true">·</span>
                        <a href="<?= w2f_e($repoUrl) ?>" target="_blank" rel="noopener"><?= w2f_e($t['transparency_repo_link']) ?></a>
                    </p>
                </div>
            </div>
        </section>

        <!-- Beta Waitlist Form -->
        <section id="beta-form" class="section section-alt">
            <div class="container">
                <div class="section-head">
                    <h2><?= w2f_e($t['form_title']) ?></h2>
                    <p><?= w2f_e($t['form_subtitle']) ?></p>
                </div>

                <?php if ($activeStatus !== null): ?>
                    <div class="banner <?= w2f_e($activeStatus['class']) ?>" role="alert">
                        <?= w2f_e($t[$activeStatus['key']]) ?>
                    </div>
                <?php endif; ?>

                <div class="form-card">
                    <form action="submit.php" method="post">
                        <input type="hidden" name="csrf_token" value="<?= w2f_e($csrfToken) ?>">
                        <input type="hidden" name="lang" value="<?= w2f_e($lang) ?>">
                        <input type="hidden" name="utm_source" value="<?= w2f_e($utm['utm_source']) ?>">
                        <input type="hidden" name="utm_medium" value="<?= w2f_e($utm['utm_medium']) ?>">
                        <input type="hidden" name="utm_campaign" value="<?= w2f_e($utm['utm_campaign']) ?>">

                        <!-- Honeypot gegen Bots (muss leer bleiben) -->
                        <div class="hp-field" aria-hidden="true">
                            <label for="website_url">Website</label>
                            <input type="text" id="website_url" name="website_url" tabindex="-1" autocomplete="off">
                        </div>

                        <div class="form-group">
                            <label for="email">
                                <?= w2f_e($t['field_email_label']) ?>
                                <span class="req-star" aria-label="<?= w2f_e($t['form_required_hint']) ?>">*</span>
                            </label>
                            <input
                                class="form-control"
                                type="email"
                                id="email"
                                name="email"
                                required
                                maxlength="254"
                                autocomplete="email"
                                placeholder="<?= w2f_e($t['field_email_placeholder']) ?>"
                                value="<?= w2f_e($old['email']) ?>"
                            >
                        </div>

                        <div class="form-group">
                            <label for="platform"><?= w2f_e($t['field_platform_label']) ?></label>
                            <select class="form-control" id="platform" name="platform">
                                <option value="android" <?= $old['platform'] === 'android' ? 'selected' : '' ?>><?= w2f_e($t['platform_android']) ?></option>
                                <option value="windows" <?= $old['platform'] === 'windows' ? 'selected' : '' ?>><?= w2f_e($t['platform_windows']) ?></option>
                                <option value="both" <?= $old['platform'] === 'both' ? 'selected' : '' ?>><?= w2f_e($t['platform_both']) ?></option>
                            </select>
                        </div>

                        <div class="form-group">
                            <label for="first_site_wish"><?= w2f_e($t['field_wish_label']) ?></label>
                            <input
                                class="form-control"
                                type="text"
                                id="first_site_wish"
                                name="first_site_wish"
                                maxlength="255"
                                placeholder="<?= w2f_e($t['field_wish_placeholder']) ?>"
                                value="<?= w2f_e($old['first_site_wish']) ?>"
                            >
                            <span class="field-hint">
                                <?= w2f_e($t['field_wish_hint']) ?>
                                <span id="wish-counter" aria-live="polite"></span>
                            </span>
                        </div>

                        <div class="form-group">
                            <div class="checkbox-group">
                                <input
                                    type="checkbox"
                                    id="cloud_interest"
                                    name="cloud_interest"
                                    value="1"
                                    <?= $old['cloud_interest'] === 1 ? 'checked' : '' ?>
                                >
                                <label for="cloud_interest">
                                    <?= w2f_e($t['field_cloud_label']) ?>
                                    <span class="checkbox-sub"><?= w2f_e($t['field_cloud_hint']) ?></span>
                                </label>
                            </div>
                        </div>

                        <div class="form-group">
                            <div class="checkbox-group">
                                <input type="checkbox" id="consent" name="consent" value="1" required>
                                <label for="consent">
                                    <?= w2f_e($t['field_consent_label']) ?>
                                    <span class="req-star" aria-label="<?= w2f_e($t['form_required_hint']) ?>">*</span>
                                </label>
                            </div>
                        </div>

                        <button class="btn btn-primary" type="submit" <?= !$dbReady ? 'disabled' : '' ?>>
                            <?= w2f_e($t['form_submit']) ?>
                        </button>

                        <?php if (!$dbReady): ?>
                            <p class="field-hint"><?= w2f_e($t['form_disabled_hint']) ?></p>
                        <?php endif; ?>

                        <p class="form-privacy">
                            <?= w2f_e($t['form_privacy_note']) ?>
                            <a href="<?= w2f_e($privacyUrl) ?>"><?= w2f_e($t['footer_privacy']) ?></a>
                        </p>
                    </form>
                </div>
            </div>
        </section>

        <!-- 4-Step BYOK Guide -->
        <section id="byok-guide" class="section">
            <div class="container">
                <div class="section-head">
                    <h2><?= w2f_e($t['guide_title']) ?></h2>
                    <p><?= w2f_e($t['guide_subtitle']) ?></p>
                </div>

                <ol class="steps-list">
                    <li class="step-card">
                        <span class="step-num" aria-hidden="true">1</span>
                        <h3><?= w2f_e($t['guide_step1_title']) ?></h3>
                        <p>
                            <?= w2f_e($t['guide_step1_body']) ?><br>
                            <a href="https://aistudio.google.com/" target="_blank" rel="noopener noreferrer"><?= w2f_e($t['guide_step1_link']) ?></a>
                        </p>
                    </li>
                    <li class="step-card">
                        <span class="step-num" aria-hidden="true">2</span>
                        <h3><?= w2f_e($t['guide_step2_title']) ?></h3>
                        <p><?= w2f_e($t['guide_step2_body']) ?></p>
                    </li>
                    <li class="step-card">
                        <span class="step-num" aria-hidden="true">3</span>
                        <h3><?= w2f_e($t['guide_step3_title']) ?></h3>
                        <p><?= w2f_e($t['guide_step3_body']) ?></p>
                    </li>
                    <li class="step-card">
                        <span class="step-num" aria-hidden="true">4</span>
                        <h3><?= w2f_e($t['guide_step4_title']) ?></h3>
                        <p><?= w2f_e($t['guide_step4_body']) ?></p>
                    </li>
                </ol>

                <div class="model-box">
                    <span><?= w2f_e($t['guide_model_label']) ?></span>
                    <code class="code-chip" id="gemini-model-name">gemini-3.5-flash-lite</code>
                    <button
                        type="button"
                        class="btn btn-secondary btn-sm"
                        data-copy-target="gemini-model-name"
                        data-copied-label="<?= w2f_e($t['guide_copied_btn']) ?>"
                        hidden
                    ><?= w2f_e($t['guide_copy_btn']) ?></button>
                </div>

                <div class="note-stack">
                    <div class="banner banner-info">
                        <?= w2f_e($t['guide_cost_note']) ?>
                        <a href="https://ai.google.dev/gemini-api/docs/pricing" target="_blank" rel="noopener noreferrer"><?= w2f_e($t['guide_pricing_link_label']) ?></a>
                    </div>
                    <div class="banner banner-warn">
                        <?= w2f_e($t['guide_eea_note']) ?>
                        <a href="https://ai.google.dev/gemini-api/terms" target="_blank" rel="noopener noreferrer"><?= w2f_e($t['guide_terms_link_label']) ?></a>
                    </div>
                </div>
            </div>
        </section>
    </main>

    <footer class="site-footer">
        <div class="container">
            <div class="footer-inner">
                <span><?= w2f_e($t['footer_tagline']) ?></span>
                <div class="footer-links">
                    <a href="<?= w2f_e($impressumUrl) ?>"><?= w2f_e($t['footer_impressum']) ?></a>
                    <a href="<?= w2f_e($privacyUrl) ?>"><?= w2f_e($t['footer_privacy']) ?></a>
                    <a href="#byok-guide"><?= w2f_e($t['footer_guide']) ?></a>
                    <a href="<?= w2f_e($deUrl) ?>" hreflang="de">DE</a>
                    <a href="<?= w2f_e($enUrl) ?>" hreflang="en">EN</a>
                </div>
            </div>
            <p class="footer-meta"><?= w2f_e($t['footer_no_trackers']) ?></p>
        </div>
    </footer>

    <script src="assets/app.js" defer></script>
</body>
</html>
