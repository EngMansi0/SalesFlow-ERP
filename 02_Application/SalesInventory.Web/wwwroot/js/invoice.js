// Invoice editor: add/remove lines and preview totals.
// The preview mirrors the server math (round half away from zero, 2 decimals);
// the server always recalculates and is the only source of truth.
(function () {
    var form = document.getElementById('invForm');
    if (!form) return;
    var body = document.getElementById('lines');
    var isSale = form.dataset.kind === 'sale';

    function r2(v) { var s = v < 0 ? -1 : 1; return s * Math.round(Math.abs(v) * 100 + 1e-9) / 100; }
    function num(el) { var v = parseFloat(el.value); return isNaN(v) ? 0 : v; }
    function fmt(v) { return v.toLocaleString('en-US', { minimumFractionDigits: 2, maximumFractionDigits: 2 }); }

    function renumber() {
        body.querySelectorAll('tr.line').forEach(function (tr, i) {
            tr.querySelectorAll('[name]').forEach(function (el) {
                el.name = el.name.replace(/Lines\[\d+\]/, 'Lines[' + i + ']');
            });
        });
    }

    function onProduct(tr, setPrice) {
        var opt = tr.querySelector('.f-prod').selectedOptions[0];
        var stockCell = tr.querySelector('.f-stock');
        if (!opt || opt.value === '0') { stockCell.textContent = '—'; return; }
        stockCell.textContent = parseFloat(opt.dataset.stock).toLocaleString('en-US');
        if (setPrice) tr.querySelector('.f-price').value = opt.dataset.price;
    }

    function recalc() {
        var sub = 0;
        body.querySelectorAll('tr.line').forEach(function (tr) {
            var q = num(tr.querySelector('.f-qty')), p = num(tr.querySelector('.f-price')), d = num(tr.querySelector('.f-disc'));
            var t = tr.querySelector('.f-prod').value !== '0' ? r2(q * p - d) : 0;
            tr.querySelector('.f-total').textContent = fmt(t);
            sub += t;
            var opt = tr.querySelector('.f-prod').selectedOptions[0];
            var short = isSale && opt && opt.value !== '0' && q > parseFloat(opt.dataset.stock);
            tr.querySelector('.f-stock').classList.toggle('text-danger', !!short);
        });
        sub = r2(sub);
        var disc = r2(num(document.getElementById('fDisc')));
        var rate = num(document.getElementById('fTax'));
        var tax = r2((sub - disc) * rate / 100);
        document.getElementById('tSub').textContent = fmt(sub);
        document.getElementById('tTax').textContent = fmt(tax);
        document.getElementById('tTotal').textContent = fmt(sub - disc + tax);
    }

    document.getElementById('addLine').addEventListener('click', function () {
        var first = body.querySelector('tr.line');
        var tr = first.cloneNode(true);
        tr.querySelector('.f-prod').value = '0';
        tr.querySelector('.f-qty').value = '1';
        tr.querySelector('.f-price').value = '0';
        tr.querySelector('.f-disc').value = '0';
        tr.querySelector('.f-stock').textContent = '—';
        body.appendChild(tr);
        renumber(); recalc();
        tr.querySelector('.f-prod').focus();
    });

    body.addEventListener('click', function (e) {
        var del = e.target.closest('.f-del');
        if (!del) return;
        var rows = body.querySelectorAll('tr.line');
        if (rows.length === 1) { rows[0].querySelector('.f-prod').value = '0'; }
        else del.closest('tr').remove();
        renumber(); recalc();
    });

    body.addEventListener('change', function (e) {
        if (e.target.classList.contains('f-prod')) onProduct(e.target.closest('tr'), true);
        recalc();
    });
    form.addEventListener('input', recalc);

    body.querySelectorAll('tr.line').forEach(function (tr) { onProduct(tr, tr.querySelector('.f-price').value === '0'); });
    recalc();
})();
