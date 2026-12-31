/* Web2Feed (AiApi) — Optionales Vanilla JS (Progressive Enhancement)
 * Die gesamte Landingpage und das Formular funktionieren zu 100 % auch ohne JavaScript.
 */
(function () {
    'use strict';

    // 1) Sanftes Scrollen fuer interne Anker-Links (respektiert prefers-reduced-motion)
    var reduceMotion = window.matchMedia && window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    if (!reduceMotion) {
        var anchorLinks = document.querySelectorAll('a[href^="#"]');
        anchorLinks.forEach(function (link) {
            link.addEventListener('click', function (ev) {
                var targetId = link.getAttribute('href');
                if (!targetId || targetId === '#') {
                    return;
                }
                var target = document.getElementById(targetId.slice(1));
                if (target) {
                    ev.preventDefault();
                    target.scrollIntoView({ behavior: 'smooth', block: 'start' });
                }
            });
        });
    }

    // 2) Copy-Button fuer den Gemini-Modellnamen im BYOK-Guide
    var copyButtons = document.querySelectorAll('[data-copy-target]');
    copyButtons.forEach(function (btn) {
        if (!navigator.clipboard || typeof navigator.clipboard.writeText !== 'function') {
            btn.hidden = true;
            return;
        }
        btn.hidden = false;
        var originalLabel = btn.textContent;
        var copiedLabel = btn.getAttribute('data-copied-label') || 'Copied!';

        btn.addEventListener('click', function () {
            var targetId = btn.getAttribute('data-copy-target');
            var el = targetId ? document.getElementById(targetId) : null;
            if (!el) {
                return;
            }
            navigator.clipboard.writeText(el.textContent.trim()).then(function () {
                btn.textContent = copiedLabel;
                window.setTimeout(function () {
                    btn.textContent = originalLabel;
                }, 1800);
            }).catch(function () {
                btn.textContent = originalLabel;
            });
        });
    });

    // 3) Dezenter Zeichenzaehler fuer das optionale Website-Wunschfeld
    var wishInput = document.getElementById('first_site_wish');
    var wishCounter = document.getElementById('wish-counter');
    if (wishInput && wishCounter) {
        var maxLen = parseInt(wishInput.getAttribute('maxlength') || '255', 10);
        var updateCounter = function () {
            wishCounter.textContent = wishInput.value.length + ' / ' + maxLen;
        };
        wishInput.addEventListener('input', updateCounter);
        updateCounter();
    }
})();
