// =========================================================
// CampusCrew - site.js
// Location : wwwroot/js/site.js
// Purpose  : Small interactive effects - scroll reveal,
//            3D tilt, hero parallax, animated progress bars.
//            Plain JavaScript, no library.
// =========================================================
(function () {
    'use strict';

    // Respect users who turned off animations in Windows/phone settings
    const reduceMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;
    // True on laptop/desktop with a mouse; false on most phones
    const canHover = window.matchMedia('(hover: hover)').matches;

    // ---------- 1. Scroll reveal ----------
    // Adds "is-visible" when an element scrolls into view.
    const revealEls = document.querySelectorAll('.cc-reveal');
    if ('IntersectionObserver' in window && !reduceMotion) {
        const observer = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add('is-visible');
                    observer.unobserve(entry.target); // animate only once
                }
            });
        }, { threshold: 0.15 });
        revealEls.forEach(function (el) { observer.observe(el); });
    } else {
        revealEls.forEach(function (el) { el.classList.add('is-visible'); });
    }

    // ---------- 2. 3D tilt on cards with data-tilt ----------
    if (canHover && !reduceMotion) {
        const maxTilt = 8; // degrees
        document.querySelectorAll('[data-tilt]').forEach(function (card) {
            card.addEventListener('mousemove', function (e) {
                const rect = card.getBoundingClientRect();
                const x = (e.clientX - rect.left) / rect.width;  // 0 = left, 1 = right
                const y = (e.clientY - rect.top) / rect.height;  // 0 = top, 1 = bottom
                const rotateY = (x - 0.5) * 2 * maxTilt;
                const rotateX = (0.5 - y) * 2 * maxTilt;
                card.style.transform =
                    'perspective(800px) rotateX(' + rotateX + 'deg) rotateY(' + rotateY + 'deg) translateY(-4px)';
                // position of the light shine
                card.style.setProperty('--mx', (x * 100) + '%');
                card.style.setProperty('--my', (y * 100) + '%');
            });
            card.addEventListener('mouseleave', function () {
                card.style.transform = '';
            });
        });
    }

    // ---------- 3. Hero parallax (3D stack + blobs follow the mouse) ----------
    const hero = document.querySelector('[data-parallax]');
    if (hero && canHover && !reduceMotion) {
        const stack = hero.querySelector('.cc-stack');
        const layers = hero.querySelectorAll('[data-depth]');

        hero.addEventListener('mousemove', function (e) {
            const rect = hero.getBoundingClientRect();
            const x = (e.clientX - rect.left) / rect.width - 0.5;  // -0.5 to 0.5
            const y = (e.clientY - rect.top) / rect.height - 0.5;

            if (stack) {
                stack.style.setProperty('--ry', (-12 + x * 20) + 'deg');
                stack.style.setProperty('--rx', (6 - y * 14) + 'deg');
            }
            layers.forEach(function (layer) {
                const depth = parseFloat(layer.dataset.depth) || 0;
                layer.style.transform = 'translate(' + (x * depth) + 'px, ' + (y * depth) + 'px)';
            });
        });

        hero.addEventListener('mouseleave', function () {
            if (stack) {
                stack.style.removeProperty('--ry');
                stack.style.removeProperty('--rx');
            }
            layers.forEach(function (layer) { layer.style.transform = ''; });
        });
    }

    // ---------- 4. Animated progress bars ----------
    // <div class="cc-progress-bar" data-progress="60"></div>
    document.querySelectorAll('[data-progress]').forEach(function (bar) {
        const value = Math.max(0, Math.min(100, parseInt(bar.dataset.progress, 10) || 0));
        setTimeout(function () { bar.style.width = value + '%'; }, 200);
    });
})();

// ---------- 5. Show / hide password ----------
// <button data-toggle-password="Password"> switches the input with id="Password"
document.querySelectorAll('[data-toggle-password]').forEach(function (button) {
    button.addEventListener('click', function () {
        const input = document.getElementById(button.dataset.togglePassword);
        if (!input) return;
        const show = input.type === 'password';
        input.type = show ? 'text' : 'password';
        button.textContent = show ? 'Hide' : 'Show';
        button.setAttribute('aria-label', show ? 'Hide password' : 'Show password');
    });
});

// ---------- 6. Animated counters ----------
// <div data-count="12" data-suffix="%">12%</div> counts up from 0 to 12
document.querySelectorAll('[data-count]').forEach(function (el) {
    const target = parseInt(el.dataset.count, 10) || 0;
    const suffix = el.dataset.suffix || '';
    const reduce = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

    if (reduce || target === 0) {
        el.textContent = target + suffix;
        return;
    }

    const duration = 1200; // milliseconds
    const start = performance.now();

    function tick(now) {
        const progress = Math.min((now - start) / duration, 1);
        const eased = 1 - Math.pow(1 - progress, 3); // fast start, slow finish
        el.textContent = Math.round(target * eased) + suffix;
        if (progress < 1) requestAnimationFrame(tick);
    }
    requestAnimationFrame(tick);
});