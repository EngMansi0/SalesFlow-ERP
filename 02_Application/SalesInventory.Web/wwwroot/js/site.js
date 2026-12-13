// SALESFLOW ERP - shared client behaviour.
(function () {
    // Confirmation dialogs: <button data-confirm="...">
    document.addEventListener('click', function (e) {
        var el = e.target.closest('[data-confirm]');
        if (el && !window.confirm(el.getAttribute('data-confirm'))) {
            e.preventDefault();
            e.stopImmediatePropagation();
        }
    }, true);

    // Prevent double submission and show the loading bar.
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (form.method && form.method.toLowerCase() === 'get') return;
        if (form.dataset.submitted === '1') { e.preventDefault(); return; }
        if (typeof $ !== 'undefined' && $(form).valid && !$(form).valid()) return;
        form.dataset.submitted = '1';
        document.body.classList.add('is-loading');
        form.querySelectorAll('button[type=submit]').forEach(function (b) { b.disabled = true; });
        // A submit button's name/value is lost when disabled, so keep it in a hidden field.
        if (e.submitter && e.submitter.name) {
            var h = document.createElement('input');
            h.type = 'hidden'; h.name = e.submitter.name; h.value = e.submitter.value;
            form.appendChild(h);
        }
    });

    window.addEventListener('pageshow', function () { document.body.classList.remove('is-loading'); });

    // Close mobile navigation when a link is chosen.
    document.addEventListener('click', function (e) {
        if (e.target.closest('.sidebar a')) document.body.classList.remove('nav-open');
    });
})();
