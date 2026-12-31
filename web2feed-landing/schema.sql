-- Web2Feed (AiApi) Landingpage — Datenbankschema (MySQL 8 / MariaDB 10.5+)
-- Charset: utf8mb4, Engine: InnoDB
-- Datenschutz: Keine Klartext-IP-Adressen, keine Tracking-Cookies.

SET NAMES utf8mb4;
SET time_zone = '+00:00';

-- 1) Wartelisten- / Beta-Anmeldungen
CREATE TABLE IF NOT EXISTS `signups` (
    `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `email` VARCHAR(254) NOT NULL,
    `platform` ENUM('android', 'windows', 'both') NOT NULL DEFAULT 'both',
    `first_site_wish` VARCHAR(255) NULL DEFAULT NULL,
    `cloud_interest` TINYINT(1) NOT NULL DEFAULT 0,
    `lang` CHAR(2) NOT NULL DEFAULT 'de',
    `utm_source` VARCHAR(64) NULL DEFAULT NULL,
    `utm_medium` VARCHAR(64) NULL DEFAULT NULL,
    `utm_campaign` VARCHAR(64) NULL DEFAULT NULL,
    `consent_at` DATETIME NOT NULL,
    `created_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    `updated_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP ON UPDATE CURRENT_TIMESTAMP,
    `unsubscribe_token` CHAR(64) NOT NULL,
    `doi_status` ENUM('not_required', 'pending', 'confirmed') NOT NULL DEFAULT 'not_required',
    `doi_token` CHAR(64) NULL DEFAULT NULL,
    `doi_confirmed_at` DATETIME NULL DEFAULT NULL,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uq_signups_email` (`email`),
    UNIQUE KEY `uq_signups_unsubscribe_token` (`unsubscribe_token`),
    UNIQUE KEY `uq_signups_doi_token` (`doi_token`),
    KEY `idx_signups_created_at` (`created_at`),
    KEY `idx_signups_utm_source` (`utm_source`),
    KEY `idx_signups_cloud_interest` (`cloud_interest`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 2) Anonymer aggregierter Seitenaufruf-Zaehler (ohne IP, ohne Cookies)
-- Hinweis: Defaults 'direct'/'none' statt NULL, damit der UNIQUE KEY in MySQL sauber greift.
CREATE TABLE IF NOT EXISTS `page_views` (
    `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `view_date` DATE NOT NULL,
    `lang` CHAR(2) NOT NULL DEFAULT 'de',
    `utm_source` VARCHAR(64) NOT NULL DEFAULT 'direct',
    `utm_medium` VARCHAR(64) NOT NULL DEFAULT 'none',
    `utm_campaign` VARCHAR(64) NOT NULL DEFAULT 'none',
    `hits` INT UNSIGNED NOT NULL DEFAULT 1,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uq_page_views_bucket` (`view_date`, `lang`, `utm_source`, `utm_medium`, `utm_campaign`),
    KEY `idx_page_views_date` (`view_date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;

-- 3) Einfaches serverseitiges Rate-Limit (nur SHA-256 Tages-Hash mit Salt, KEINE Klartext-IP!)
-- Alte Eintraege (> 2 Tage) werden automatisch bei neuen Anfragen bereinigt.
CREATE TABLE IF NOT EXISTS `rate_limits` (
    `id` BIGINT UNSIGNED NOT NULL AUTO_INCREMENT,
    `ip_day_hash` CHAR(64) NOT NULL,
    `action` VARCHAR(32) NOT NULL DEFAULT 'signup',
    `window_date` DATE NOT NULL,
    `attempts` INT UNSIGNED NOT NULL DEFAULT 1,
    `last_attempt_at` DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
    PRIMARY KEY (`id`),
    UNIQUE KEY `uq_rate_limits_bucket` (`ip_day_hash`, `action`, `window_date`),
    KEY `idx_rate_limits_window_date` (`window_date`)
) ENGINE=InnoDB DEFAULT CHARSET=utf8mb4 COLLATE=utf8mb4_unicode_ci;
