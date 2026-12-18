"""
شرح مبسط لقاعدة بيانات SALESFLOW ERP: ERD و ERS و SQL Script (عربي، من اليمين لليسار).

Takes the ERD/ERS drawings from Delivery_Document.html (written by build_delivery.py, which reads the
live schema) and the table code from 01_Database/SQL_Scripts, so it runs without a database connection.
Output: DB_Explained.html, printed to SalesFlow_DB_Explained.pdf with Edge.
Usage: python build_db_explainer.py      (run build_delivery.py first if the schema changed)
"""
import base64, html, pathlib, re

ROOT = pathlib.Path(__file__).resolve().parent
PROJ = ROOT.parent
E = html.escape

delivery = (ROOT / "Delivery_Document.html").read_text(encoding="utf-8")
ERD = re.search(r'<svg viewBox="[^"]+" class="erd".*?</svg>', delivery, re.S).group(0).replace('viewBox="0 0 1120 ', 'viewBox="-14 0 1148 ', 1)
ERS = re.search(r'<svg viewBox="[^"]+" class="ers".*?</svg>', delivery, re.S).group(0)
schema = (PROJ / "01_Database" / "SQL_Scripts" / "01_CreateSchema.sql").read_text(encoding="utf-8-sig")
logo = "data:image/svg+xml;base64," + base64.b64encode((PROJ / "02_Application/SalesInventory.Web/wwwroot/images/logo.svg").read_bytes()).decode()


def table_sql(name):
    block = re.search(rf"CREATE TABLE dbo\.{name}\s*\(.*?\n\);", schema, re.S).group(0)
    return "\n".join(l for l in block.splitlines() if l.strip())


KW = r"\b(SELECT|FROM|LEFT JOIN|JOIN|WHERE|GROUP BY|ORDER BY|ON|SUM|COUNT|ISNULL|MONTH|DESC|CREATE TABLE|INT|IDENTITY|NOT NULL|NULL|DECIMAL|NVARCHAR|BIT|DATETIME2|DEFAULT|CONSTRAINT|PRIMARY KEY|FOREIGN KEY|REFERENCES|UNIQUE|CHECK|AS|PERSISTED|CONVERT|AND|SYSDATETIME)\b"


def hl(code):
    return re.sub(KW, r"<b>\1</b>", E(code))


CSS = """
@page { size: A4; margin: 0; }
@page land { size: A4 landscape; margin: 0; }
:root { --navy:#0f2a5c; --blue:#1e5bd8; --teal:#0d9488; --sky:#eaf1fd; --mint:#e6f6f4; --sand:#fff4d6; --ink:#1d2939; --muted:#5b6475; }
* { box-sizing: border-box; }
body { margin:0; font-family:"Segoe UI", Tahoma, Arial, sans-serif; color:var(--ink); font-size:13.5px; line-height:1.75;
       direction:rtl; -webkit-print-color-adjust:exact; print-color-adjust:exact; }
.page { width:210mm; height:297mm; padding:15mm 16mm 14mm; position:relative; page-break-after:always; overflow:hidden; }
.page.land { page:land; width:297mm; height:210mm; padding:11mm 13mm 10mm; }
.frame { position:absolute; inset:7mm; border:2.5px dotted var(--teal); border-radius:3px; }
.foot { position:absolute; bottom:9.5mm; left:16mm; right:16mm; display:flex; justify-content:space-between; font-size:9.5px; color:var(--muted); }
.bar { display:flex; justify-content:space-between; align-items:center; background:var(--navy); color:#fff; font-weight:800; font-size:15px;
       padding:6px 14px; border-radius:3px; border-bottom:3px solid var(--teal); }
.bar span:last-child { font-size:12px; letter-spacing:1px; color:#9fe3da; direction:ltr; }
h1 { font-size:30px; color:var(--navy); margin:0; line-height:1.35; }
h2 { color:var(--navy); font-size:19px; margin:12px 0 8px; }
h2 .n { display:inline-block; background:var(--teal); color:#fff; border-radius:50%; width:28px; height:28px; line-height:28px; text-align:center; font-size:15px; margin-inline-end:6px; }
h3 { color:var(--navy); font-size:15px; margin:12px 0 5px; }
p { margin:0 0 8px; text-align:justify; }
.ltr { direction:ltr; unicode-bidi:isolate; }
.lead { font-size:14.5px; color:#344054; }
.box { border-radius:6px; padding:9px 12px; margin:8px 0; font-size:13px; }
.tip { background:var(--mint); border-inline-start:4px solid var(--teal); }
.note { background:var(--sky); border-inline-start:4px solid var(--blue); }
.warn { background:var(--sand); border-inline-start:4px solid #d4a017; }
table.t { width:100%; border-collapse:collapse; font-size:12.4px; margin:4px 0 8px; }
.t th { background:var(--navy); color:#fff; padding:6px 8px; font-weight:700; }
.t td { border:1px solid #c9d2df; padding:5px 8px; vertical-align:top; }
.t tr:nth-child(even) td { background:#f7f9fc; }
.t td.k { font-weight:700; color:var(--navy); white-space:nowrap; }
code, .c { font-family:Consolas,"Courier New",monospace; direction:ltr; unicode-bidi:isolate; background:#eef2f7; padding:0 4px; border-radius:3px; font-size:12px; }
pre.sql { direction:ltr; text-align:left; font-family:Consolas,"Courier New",monospace; font-size:10.6px; line-height:1.45; margin:0;
          background:#0f1b33; color:#e6edf7; padding:10px 12px; border-radius:6px; white-space:pre-wrap; }
pre.sql b { color:#7dd3c8; font-weight:700; }
pre.sql i { color:#fbbf24; font-style:normal; font-weight:800; }
.flow { display:flex; gap:6px; align-items:stretch; margin:10px 0 6px; }
.flow div { flex:1; background:var(--sky); border-radius:6px; padding:8px 6px; text-align:center; font-size:12px; position:relative; }
.flow div b { display:block; color:var(--navy); font-size:14px; }
.flow div.on { background:var(--navy); color:#dbe7ff; } .flow div.on b { color:#fff; }
.flow .arrow { flex:0 0 18px !important; background:none !important; padding:0 !important; color:var(--teal); font-size:20px; line-height:60px; }
.toc { list-style:none; padding:0; margin:12px 0; counter-reset:t; }
.toc li { counter-increment:t; padding:7px 10px; border-bottom:1px solid #e3e8f0; font-size:14.5px; display:flex; justify-content:space-between; }
.toc li::before { content:counter(t); background:var(--teal); color:#fff; border-radius:50%; width:24px; height:24px; text-align:center; line-height:24px; font-size:13px; margin-inline-end:10px; flex:0 0 24px; }
.toc li span:first-child { flex:1; } .toc li span:last-child { color:var(--muted); font-size:12.5px; }
.cover-top { display:flex; align-items:center; gap:14px; margin:18mm 0 8mm; }
.cover-top img { width:70px; height:70px; }
.brand { font-size:26px; font-weight:800; color:var(--navy); direction:ltr; } .brand span { color:var(--teal); }
.chips { display:flex; gap:8px; margin:10px 0 4px; } .chips span { background:var(--mint); color:#0b6b62; border-radius:20px; padding:4px 14px; font-weight:700; font-size:13px; direction:ltr; }
.g2 { display:grid; grid-template-columns:1fr 1fr; gap:12px; }
.g2c { display:grid; grid-template-columns:1.05fr 1fr;
 gap:14px; align-items:start; }
svg { direction:ltr; font-family:"Segoe UI", Tahoma, Arial; display:block; }
.page.land svg.erd, .page.land svg.ers { height:158mm; width:auto; max-width:100%; margin:0 auto; }
.dhead { background:#cfe8f3; border:1px solid #333; text-align:center; font-weight:800; font-size:14px; padding:3px; margin:4px 0 6px; direction:ltr; }
.legend { font-size:11px; color:var(--muted); text-align:center; margin-top:4px; } .legend i { display:inline-block; width:12px; height:10px; border:1px solid #999; margin:0 4px -1px; }
.erd .en { fill:#e8f5d6; stroke:#4d7c0f; stroke-width:1.6; } .erd .et { font-size:15px; font-weight:800; fill:#1d2939; text-anchor:middle; }
.erd .et2 { font-size:9.5px; fill:#667085; text-anchor:middle; }
.erd .dia { fill:#b23a3a; stroke:#7f1d1d; } .erd .dt { font-size:11.5px; font-weight:700; fill:#fff; text-anchor:middle; }
.erd .at { stroke:#64748b; stroke-width:1; } .erd .att { font-size:11px; fill:#1d2939; text-anchor:middle; font-weight:600; }
.erd .pkt { text-decoration:underline; font-weight:800; } .erd .al { stroke:#64748b; } .erd .rl { stroke:#334155; stroke-width:1.5; }
.erd .card { font-size:14px; font-weight:800; fill:#111; text-anchor:middle; paint-order:stroke; stroke:#fff; stroke-width:4px; }
.ers .tb { fill:#fff; stroke:#222; stroke-width:1.2; } .ers .th { fill:#fff; stroke:#222; } .ers .tht { font-size:12px; font-weight:800; fill:#111; text-anchor:middle; }
.ers .tht2 { font-size:8.5px; fill:#667085; text-anchor:middle; } .ers .pkc { fill:#f4c7c3; } .ers .fkc { fill:#bfe3f0; }
.ers .rowl { stroke:#888; stroke-width:.6; } .ers .cn { font-size:10px; fill:#111; text-anchor:end; font-weight:600; }
.ers .ck { font-size:8.5px; font-weight:800; fill:#7f1d1d; } .ers .fk { fill:none; stroke-width:1.3; }
.mini text { font-family:"Segoe UI", Tahoma, Arial; }
.qa dt { font-weight:800; color:var(--navy); margin-top:9px; } .qa dt::before { content:"س: "; color:var(--teal); }
.qa dd { margin:2px 0 0; padding-inline-start:20px; } .qa dd::before { content:"ج: "; font-weight:800; color:#b45309; }
"""

pages = []


def page(body, land=False):
    pages.append((body, land))


BAR = '<div class="bar"><span>شرح قاعدة البيانات — ERD · ERS · SQL</span><span>SALESFLOW ERP</span></div>'

# ---------------------------------------------------------------- mini drawings
MINI_SYMBOLS = """<svg class="mini" viewBox="0 0 560 150" width="100%">
<rect x="14" y="48" width="110" height="44" rx="3" fill="#e8f5d6" stroke="#4d7c0f" stroke-width="1.6"/>
<text x="69" y="76" text-anchor="middle" font-size="16" font-weight="800" fill="#1d2939">كيان</text>
<ellipse cx="208" cy="70" rx="58" ry="22" fill="#dbeafe" stroke="#64748b"/>
<text x="208" y="75" text-anchor="middle" font-size="14" fill="#1d2939">صفة</text>
<ellipse cx="336" cy="70" rx="58" ry="22" fill="#dbeafe" stroke="#64748b"/>
<text x="336" y="75" text-anchor="middle" font-size="14" font-weight="800" text-decoration="underline" fill="#1d2939">مفتاح أساسي</text>
<polygon points="468,44 520,70 468,96 416,70" fill="#b23a3a" stroke="#7f1d1d"/>
<text x="468" y="75" text-anchor="middle" font-size="14" font-weight="700" fill="#fff">علاقة</text>
<text x="69" y="122" text-anchor="middle" font-size="12" fill="#5b6475">مستطيل</text>
<text x="208" y="122" text-anchor="middle" font-size="12" fill="#5b6475">شكل بيضاوي</text>
<text x="336" y="122" text-anchor="middle" font-size="12" fill="#5b6475">بيضاوي + خط تحت الاسم</text>
<text x="468" y="122" text-anchor="middle" font-size="12" fill="#5b6475">معيّن</text>
</svg>"""

MINI_ERD = """<svg class="mini" viewBox="0 0 640 210" width="100%">
<line x1="120" y1="120" x2="320" y2="120" stroke="#334155" stroke-width="1.6"/>
<line x1="320" y1="120" x2="520" y2="120" stroke="#334155" stroke-width="1.6"/>
<line x1="520" y1="120" x2="470" y2="40" stroke="#64748b"/><line x1="520" y1="120" x2="590" y2="40" stroke="#64748b"/>
<line x1="120" y1="120" x2="60" y2="190" stroke="#64748b"/><line x1="120" y1="120" x2="190" y2="190" stroke="#64748b"/>
<ellipse cx="470" cy="32" rx="56" ry="18" fill="#dcfce7" stroke="#64748b"/><text x="470" y="37" text-anchor="middle" font-size="13" font-weight="800" text-decoration="underline">كود العميل</text>
<ellipse cx="590" cy="32" rx="48" ry="18" fill="#dcfce7" stroke="#64748b"/><text x="590" y="37" text-anchor="middle" font-size="13">اسم العميل</text>
<ellipse cx="60" cy="190" rx="58" ry="18" fill="#dcfce7" stroke="#64748b"/><text x="60" y="195" text-anchor="middle" font-size="13" font-weight="800" text-decoration="underline">كود الفاتورة</text>
<ellipse cx="190" cy="190" rx="52" ry="18" fill="#dcfce7" stroke="#64748b"/><text x="190" y="195" text-anchor="middle" font-size="13">الإجمالي</text>
<rect x="460" y="96" width="120" height="48" rx="3" fill="#e8f5d6" stroke="#4d7c0f" stroke-width="1.6"/><text x="520" y="126" text-anchor="middle" font-size="17" font-weight="800">العملاء</text>
<rect x="56" y="96" width="128" height="48" rx="3" fill="#e8f5d6" stroke="#4d7c0f" stroke-width="1.6"/><text x="120" y="126" text-anchor="middle" font-size="17" font-weight="800">فواتير البيع</text>
<polygon points="320,94 372,120 320,146 268,120" fill="#b23a3a" stroke="#7f1d1d"/><text x="320" y="125" text-anchor="middle" font-size="14" font-weight="700" fill="#fff">يشتري</text>
<text x="420" y="110" text-anchor="middle" font-size="18" font-weight="800">1</text><text x="220" y="110" text-anchor="middle" font-size="18" font-weight="800">M</text>
</svg>"""


def mini_table(x, y, title, rows, w=170):
    """rows: list of (name, kind) kind in '', 'pk', 'fk'. Returns svg parts and the y centre of each row."""
    out = [f'<rect x="{x}" y="{y}" width="{w}" height="{30 + 24 * len(rows)}" fill="#fff" stroke="#222" stroke-width="1.3"/>',
           f'<text x="{x + w / 2}" y="{y + 20}" text-anchor="middle" font-size="14" font-weight="800">{title}</text>']
    ys = {}
    for i, (n, k) in enumerate(rows):
        ry = y + 30 + 24 * i
        fill = {"pk": "#f4c7c3", "fk": "#bfe3f0"}.get(k)
        if fill:
            out.append(f'<rect x="{x}" y="{ry}" width="{w}" height="24" fill="{fill}"/>')
        out.append(f'<line x1="{x}" y1="{ry}" x2="{x + w}" y2="{ry}" stroke="#888" stroke-width=".7"/>')
        out.append(f'<text x="{x + w - 8}" y="{ry + 17}" text-anchor="end" font-size="13" font-weight="600">{n}</text>')
        if k:
            out.append(f'<text x="{x + 7}" y="{ry + 17}" font-size="11" font-weight="800" fill="#7f1d1d">{k.upper()[0]}.K</text>')
        ys[n] = ry + 12
    return out, ys


def mini_ers_1m():
    a, ya = mini_table(400, 10, "العملاء", [("كود العميل", "pk"), ("اسم العميل", ""), ("الهاتف", "")])
    b, yb = mini_table(40, 10, "فواتير البيع", [("كود الفاتورة", "pk"), ("رقم الفاتورة", ""), ("كود العميل", "fk"), ("الإجمالي", "")])
    line = f'<path d="M210,{yb["كود العميل"]} L305,{yb["كود العميل"]} L305,{ya["كود العميل"]} L400,{ya["كود العميل"]}" fill="none" stroke="#0d9488" stroke-width="2"/><circle cx="400" cy="{ya["كود العميل"]}" r="4" fill="#0d9488"/>'
    return f'<svg class="mini" viewBox="0 0 610 140" width="100%">{"".join(a + b)}{line}</svg>'


def mini_ers_mm():
    a, ya = mini_table(430, 10, "فواتير البيع", [("كود الفاتورة", "pk"), ("رقم الفاتورة", ""), ("التاريخ", "")], w=160)
    m, ym = mini_table(225, 10, "بنود فواتير البيع", [("كود البند", "pk"), ("كود الفاتورة", "fk"), ("كود الصنف", "fk"), ("الكمية", ""), ("سعر الوحدة", "")], w=170)
    p, yp = mini_table(20, 10, "الأصناف", [("كود الصنف", "pk"), ("اسم الصنف", ""), ("سعر البيع", "")], w=160)
    l1 = f'<path d="M395,{ym["كود الفاتورة"]} L412,{ym["كود الفاتورة"]} L412,{ya["كود الفاتورة"]} L430,{ya["كود الفاتورة"]}" fill="none" stroke="#1e5bd8" stroke-width="2"/><circle cx="430" cy="{ya["كود الفاتورة"]}" r="4" fill="#1e5bd8"/>'
    l2 = f'<path d="M225,{ym["كود الصنف"]} L203,{ym["كود الصنف"]} L203,{yp["كود الصنف"]} L180,{yp["كود الصنف"]}" fill="none" stroke="#b45309" stroke-width="2"/><circle cx="180" cy="{yp["كود الصنف"]}" r="4" fill="#b45309"/>'
    return f'<svg class="mini" viewBox="0 0 610 165" width="100%">{"".join(a + m + p)}{l1}{l2}</svg>'


# ---------------------------------------------------------------- 1. cover + contents
page(f"""<div class="cover-top"><img src="{logo}"><div><div class="brand">SALES<span>FLOW</span> ERP</div><div style="color:var(--muted)">منظومة إدارة المبيعات والمخازن</div></div></div>
<h1>شرح قاعدة البيانات خطوة بخطوة</h1>
<div class="chips"><span>ERD</span><span>ERS</span><span>SQL Script</span></div>
<p class="lead" style="margin-top:10px">ملف مبسط يشرح كيف صُممت قاعدة بيانات <b class="ltr">SalesInventoryDB</b>: من فكرة الكيانات والعلاقات (ERD)، إلى الجداول والمفاتيح (ERS)، إلى الكود الذي ينشئها فعلًا على SQL Server (Script). كل الأمثلة من المشروع نفسه.</p>
<h3 style="margin-top:18px">المحتويات</h3>
<ol class="toc">
<li><span>رحلة التصميم والمصطلحات الأساسية</span><span>صفحة 2</span></li>
<li><span>الـ ERD: الرموز وطريقة القراءة</span><span>صفحة 3</span></li>
<li><span>الـ ERD الكامل للمشروع</span><span>صفحة 4</span></li>
<li><span>العلاقات الاثنتا عشرة وأنواعها</span><span>صفحة 5</span></li>
<li><span>من ERD إلى ERS: قواعد التحويل</span><span>صفحة 6</span></li>
<li><span>الـ ERS الكامل للمشروع</span><span>صفحة 7</span></li>
<li><span>SQL: أنواع البيانات والقيود</span><span>صفحة 8</span></li>
<li><span>قراءة سكريبت جدول سطرًا بسطر</span><span>صفحة 9</span></li>
<li><span>ملفات السكريبت وترتيب التشغيل</span><span>صفحة 10</span></li>
<li><span>استعلامات SELECT أساسية</span><span>صفحة 11</span></li>
<li><span>أسئلة متوقعة في المناقشة</span><span>صفحة 12</span></li>
</ol>
<div class="box tip" style="margin-top:16px"><b>إعداد:</b> م. محمد أحمد منسي — مشروع مادة قواعد البيانات 1</div>""")

# ---------------------------------------------------------------- 2. journey + glossary
page(BAR + """<h2><span class="n">1</span>رحلة التصميم</h2>
<p>أي قاعدة بيانات تمر بنفس المراحل. نبدأ بالكلام (ماذا تحتاج الشركة؟)، ثم نرسم، ثم نحوّل الرسم إلى جداول، ثم نكتب الكود.</p>
<div class="flow">
<div><b>المتطلبات</b>ماذا نحفظ؟<br>أصناف، عملاء، فواتير...</div><div class="arrow">◄</div>
<div class="on"><b>ERD</b>رسم الكيانات<br>والعلاقات بينها</div><div class="arrow">◄</div>
<div class="on"><b>ERS</b>الجداول والحقول<br>والمفاتيح</div><div class="arrow">◄</div>
<div class="on"><b>SQL Script</b>كود ينشئ الجداول<br>على SQL Server</div><div class="arrow">◄</div>
<div><b>البيانات</b>إدخال السجلات<br>والاستعلام عنها</div>
</div>
<h3 style="font-size:17px">المصطلحات الأساسية</h3>
<table class="t"><thead><tr><th>المصطلح</th><th>معناه ببساطة</th><th>مثال من المشروع</th></tr></thead><tbody>
<tr><td class="k">كيان <span class="ltr">Entity</span></td><td>شيء نريد حفظ بيانات عنه. يصبح جدولًا.</td><td>العملاء، الأصناف، فواتير البيع</td></tr>
<tr><td class="k">صفة <span class="ltr">Attribute</span></td><td>معلومة واحدة عن الكيان. تصبح عمودًا (حقلًا).</td><td>اسم العميل، سعر البيع، تاريخ الفاتورة</td></tr>
<tr><td class="k">سجل <span class="ltr">Record</span></td><td>صف واحد في الجدول = عنصر واحد.</td><td>العميل «مكتب السلام للمحاسبة»</td></tr>
<tr><td class="k">مفتاح أساسي <span class="ltr">PK</span></td><td>حقل لا يتكرر ولا يكون فارغًا، يميز كل سجل.</td><td>كود العميل <code>CustomerID</code></td></tr>
<tr><td class="k">مفتاح أجنبي <span class="ltr">FK</span></td><td>حقل في جدول يشير إلى المفتاح الأساسي في جدول آخر، وهو الذي يربط الجداول.</td><td><code>CustomerID</code> داخل جدول فواتير البيع</td></tr>
<tr><td class="k">علاقة <span class="ltr">Relationship</span></td><td>ارتباط منطقي بين كيانين، يُكتب كفعل.</td><td>العميل <b>يشتري</b> فاتورة</td></tr>
<tr><td class="k">درجة العلاقة <span class="ltr">Cardinality</span></td><td>كم سجل من هنا يقابل كم سجل من هناك: <span class="ltr">1:1</span> أو <span class="ltr">1:M</span> أو <span class="ltr">M:M</span>.</td><td>عميل واحد ← فواتير كثيرة <span class="ltr">(1:M)</span></td></tr>
<tr><td class="k">قيد <span class="ltr">Constraint</span></td><td>قاعدة تفرضها القاعدة نفسها فلا تقبل بيانات خاطئة.</td><td>الكمية يجب أن تكون أكبر من صفر</td></tr>
</tbody></table>
<div class="box note">في مشروعنا <b>16 جدولًا</b>: 13 جدولًا للعمل (بيانات أساسية، مبيعات، مشتريات، مخزون) + 3 جداول إدارية (المستخدمون، سجل العمليات، إصدار القاعدة).</div>""")

# ---------------------------------------------------------------- 3. ERD symbols
page(BAR + f"""<h2><span class="n">2</span>الـ ERD: مخطط الكيانات والعلاقات</h2>
<p><b class="ltr">ERD = Entity Relationship Diagram</b>. رسم يوضح <b>ماذا</b> نحفظ و<b>كيف</b> ترتبط الأشياء ببعضها، قبل أي كود. نستخدم رموز «تشين» (Chen) الأربعة:</p>
{MINI_SYMBOLS}
<h3>مثال صغير من المشروع</h3>
{MINI_ERD}
<div class="box tip"><b>طريقة القراءة:</b> نقرأ العلاقة من الطرفين:
<br>• العميل الواحد <b>يشتري</b> فواتير كثيرة <span class="ltr">(M)</span>.
<br>• فاتورة البيع الواحدة تخص عميلًا واحدًا <span class="ltr">(1)</span>.
<br>إذن العلاقة <b>واحد لمتعدد</b> <span class="ltr">(1 : M)</span>.</div>
<h3>خطوات رسم الـ ERD لأي مشروع</h3>
<table class="t"><tbody>
<tr><td class="k">1</td><td>اكتب الأسماء المهمة في وصف النظام: صنف، عميل، فاتورة، مخزن ← هذه هي <b>الكيانات</b>.</td></tr>
<tr><td class="k">2</td><td>لكل كيان اكتب معلوماته: الاسم، السعر، التاريخ... ← هذه هي <b>الصفات</b>، واختر منها مفتاحًا أساسيًا.</td></tr>
<tr><td class="k">3</td><td>ابحث عن الأفعال بين الكيانات: يشتري، يورّد، يحتوي ← هذه هي <b>العلاقات</b>.</td></tr>
<tr><td class="k">4</td><td>لكل علاقة اسأل سؤالين: «كم من هذا لواحد من ذاك؟» والعكس ← تحصل على <b>1</b> أو <b>M</b> لكل طرف.</td></tr>
</tbody></table>""")

# ---------------------------------------------------------------- 4. full ERD
page(f"""<h2 style="margin-top:0"><span class="n">3</span>الـ ERD الكامل لمشروع SALESFLOW ERP</h2>
<div class="dhead">Entity Relationship Diagram (ERD) &nbsp; — &nbsp; 11 entities &nbsp; · &nbsp; 12 relationships</div>{ERD}
<div class="legend">المستطيل = كيان · البيضاوي = صفة (المسطّر = مفتاح أساسي) · المعيّن الأحمر = علاقة · الرقم 1 أو M = درجة العلاقة عند كل طرف</div>""", land=True)

# ---------------------------------------------------------------- 5. relationships
rels = [("التصنيفات", "ينتمي", "الأصناف", "1:M", "التصنيف الواحد يضم أصنافًا كثيرة"),
        ("وحدات القياس", "يُقاس بـ", "الأصناف", "1:M", "وحدة «قطعة» تستخدمها أصناف كثيرة"),
        ("العملاء", "يشتري", "فواتير البيع", "1:M", "العميل له فواتير كثيرة"),
        ("الموردون", "يورّد", "فواتير الشراء", "1:M", "المورد له فواتير شراء كثيرة"),
        ("المخازن", "يصرف", "فواتير البيع", "1:M", "كل فاتورة بيع تُصرف من مخزن واحد"),
        ("المخازن", "يستلم", "فواتير الشراء", "1:M", "كل فاتورة شراء تُستلم في مخزن واحد"),
        ("فواتير البيع", "يُحصَّل", "مقبوضات العملاء", "1:M", "الفاتورة تُدفع على دفعة أو أكثر"),
        ("فواتير الشراء", "يُسدَّد", "مدفوعات الموردين", "1:M", "فاتورة الشراء تُسدد على دفعات"),
        ("الأصناف", "يتحرك", "حركات المخزون", "1:M", "الصنف له حركات وارد ومنصرف كثيرة"),
        ("المخازن", "يحتوي", "حركات المخزون", "1:M", "كل حركة تخص مخزنًا واحدًا"),
        ("الأصناف", "بند بيع", "فواتير البيع", "M:M", "يُفك بجدول «بنود فواتير البيع»"),
        ("الأصناف", "بند شراء", "فواتير الشراء", "M:M", "يُفك بجدول «بنود فواتير الشراء»")]
rows = "".join(f'<tr><td>{i}</td><td class="k">{a}</td><td>{v}</td><td class="k">{b}</td><td class="ltr" style="text-align:center;font-weight:800;color:{"#b45309" if t == "M:M" else "#0d9488"}">{t}</td><td>{d}</td></tr>' for i, (a, v, b, t, d) in enumerate(rels, 1))
page(BAR + f"""<h2><span class="n">4</span>العلاقات في المشروع وأنواعها</h2>
<table class="t"><thead><tr><th>#</th><th>الكيان</th><th>العلاقة</th><th>الكيان</th><th>النوع</th><th>المعنى</th></tr></thead><tbody>{rows}</tbody></table>
<div class="g2">
<div class="box note"><b>1 : 1 (واحد لواحد)</b><br>كل سجل هنا يقابله سجل واحد فقط هناك. لا يوجد في مشروعنا؛ مثال عام: شخص ↔ رقم قومي.</div>
<div class="box tip"><b>1 : M (واحد لمتعدد)</b><br>أشهر نوع، وهو 10 من 12 علاقة عندنا. يُنفَّذ بوضع مفتاح أجنبي في جدول طرف الـ M.</div>
</div>
<div class="box warn"><b>M : M (متعدد لمتعدد)</b><br>الفاتورة فيها أصناف كثيرة، والصنف يظهر في فواتير كثيرة. قاعدة البيانات لا تخزن هذه العلاقة مباشرة، فنضيف <b>جدولًا وسيطًا</b> (بنود الفاتورة) فيه مفتاحان أجنبيان، ونضع فيه صفات العلاقة نفسها: الكمية، سعر الوحدة، الخصم.</div>""")

# ---------------------------------------------------------------- 6. ERD -> ERS rules
page(BAR + f"""<h2><span class="n">5</span>من ERD إلى ERS: قواعد التحويل</h2>
<p><b class="ltr">ERS = Entity Relationship Schema</b>. هو نفس التصميم لكن في صورة <b>جداول</b> بحقولها ومفاتيحها، جاهزة لتُكتب بـ SQL. التحويل يتم بأربع قواعد ثابتة:</p>
<table class="t"><thead><tr><th>في الـ ERD</th><th>يصبح في الـ ERS</th><th>مثال</th></tr></thead><tbody>
<tr><td class="k">كيان</td><td>جدول</td><td>كيان «العملاء» ← جدول <code>Customers</code></td></tr>
<tr><td class="k">صفة</td><td>عمود، والصفة المسطّرة تصبح <b>P.K</b></td><td>«كود العميل» ← <code>CustomerID</code> مفتاح أساسي</td></tr>
<tr><td class="k">علاقة <span class="ltr">1:M</span></td><td>مفتاح أجنبي <b>F.K</b> في جدول طرف الـ M</td><td><code>CustomerID</code> يُضاف إلى <code>SalesInvoices</code></td></tr>
<tr><td class="k">علاقة <span class="ltr">M:M</span></td><td>جدول وسيط فيه مفتاحان أجنبيان</td><td><code>SalesInvoiceItems</code> بين الفواتير والأصناف</td></tr>
</tbody></table>
<h3>مثال 1: علاقة 1:M (العملاء ← فواتير البيع)</h3>
{mini_ers_1m()}
<p style="margin-top:6px">المفتاح الأجنبي <b>كود العميل</b> وُضع في جدول الفواتير (طرف الـ M)، وليس العكس؛ لأن الفاتورة لها عميل واحد، أما العميل فله فواتير كثيرة لا يمكن وضعها في خانة واحدة.</p>
<h3>مثال 2: علاقة M:M (فواتير البيع ↔ الأصناف)</h3>
{mini_ers_mm()}
<div class="legend"><i style="background:#f4c7c3"></i>مفتاح أساسي P.K &nbsp; <i style="background:#bfe3f0"></i>مفتاح أجنبي F.K &nbsp; — الخط يخرج من F.K وينتهي بنقطة عند P.K</div>""")

# ---------------------------------------------------------------- 7. full ERS
page(f"""<h2 style="margin-top:0"><span class="n">6</span>الـ ERS الكامل لمشروع SALESFLOW ERP</h2>
<div class="dhead">Entity Relationship Schema (ERS) &nbsp; — &nbsp; 16 tables &nbsp; · &nbsp; 14 foreign keys</div>{ERS}
<div class="legend"><i style="background:#f4c7c3"></i>المفتاح الأساسي P.K &nbsp; <i style="background:#bfe3f0"></i>المفتاح الأجنبي F.K &nbsp; — كل خط ملوّن يربط F.K بالـ P.K الذي يشير إليه. الصف السفلي جداول إدارية بلا علاقات.</div>""", land=True)

# ---------------------------------------------------------------- 8. SQL types & constraints
page(BAR + """<h2><span class="n">7</span>SQL Script: أنواع البيانات والقيود</h2>
<p>الـ <b class="ltr">SQL Script</b> هو ترجمة الـ ERS إلى أوامر تنفذها SQL Server. كل جدول يُنشأ بأمر <code>CREATE TABLE</code>، ولكل عمود <b>نوع بيانات</b>، وعلى الجدول <b>قيود</b> تحمي البيانات.</p>
<h3>أنواع البيانات المستخدمة</h3>
<table class="t"><thead><tr><th>النوع</th><th>يُستخدم لـ</th><th>مثال من المشروع</th></tr></thead><tbody>
<tr><td class="k c">INT</td><td>أرقام صحيحة، وخاصة المفاتيح</td><td><code>ProductID</code>، <code>CustomerID</code></td></tr>
<tr><td class="k c">NVARCHAR(n)</td><td>نص بأي لغة (عربي وإنجليزي)، بحد أقصى n حرف</td><td><code>ProductName NVARCHAR(150)</code></td></tr>
<tr><td class="k c">DECIMAL(18,2)</td><td>مبالغ مالية دقيقة بكسرين عشريين</td><td><code>SalePrice</code>، <code>TotalAmount</code></td></tr>
<tr><td class="k c">DECIMAL(18,3)</td><td>كميات قد تكون كسرية</td><td><code>Quantity</code>، <code>QuantityIn</code></td></tr>
<tr><td class="k c">DATETIME2</td><td>تاريخ ووقت</td><td><code>InvoiceDate</code>، <code>CreatedAt</code></td></tr>
<tr><td class="k c">BIT</td><td>نعم / لا (1 أو 0)</td><td><code>IsActive</code></td></tr>
</tbody></table>
<h3>القيود (Constraints)</h3>
<table class="t"><thead><tr><th>القيد</th><th>وظيفته</th><th>مثال من المشروع</th></tr></thead><tbody>
<tr><td class="k c">PRIMARY KEY</td><td>يميز كل سجل؛ لا تكرار ولا فراغ</td><td><code>PK_Customers (CustomerID)</code></td></tr>
<tr><td class="k c">IDENTITY(1,1)</td><td>ترقيم تلقائي يبدأ من 1 ويزيد 1</td><td>كود الصنف يُولَّد تلقائيًا</td></tr>
<tr><td class="k c">FOREIGN KEY</td><td>يربط بجدول آخر ويمنع الإشارة لسجل غير موجود</td><td>لا يمكن فاتورة لعميل غير موجود</td></tr>
<tr><td class="k c">NOT NULL</td><td>الحقل إجباري</td><td>اسم الصنف لا يُترك فارغًا</td></tr>
<tr><td class="k c">UNIQUE</td><td>القيمة لا تتكرر في الجدول</td><td>رمز العميل، رقم الفاتورة، الباركود</td></tr>
<tr><td class="k c">CHECK</td><td>شرط يجب أن يتحقق</td><td><code>CHECK (Quantity &gt; 0)</code></td></tr>
<tr><td class="k c">DEFAULT</td><td>قيمة تلقائية إن لم تُدخل</td><td><code>IsActive DEFAULT 1</code></td></tr>
<tr><td class="k c">AS ... PERSISTED</td><td>عمود محسوب من أعمدة أخرى ومحفوظ</td><td>إجمالي البند = الكمية × السعر − الخصم</td></tr>
</tbody></table>""")

# ---------------------------------------------------------------- 9. annotated table
code = table_sql("SalesInvoiceItems")
marks = [("SalesInvoiceItemID INT", "1"), ("SalesInvoiceID INT", "2"), ("Quantity DECIMAL", "3"), ("DiscountAmount DECIMAL", "4"),
         ("LineTotal AS", "5"), ("CONSTRAINT PK_SalesInvoiceItems", "6"), ("CONSTRAINT FK_SalesInvoiceItems_Invoices", "7"),
         ("CONSTRAINT CK_SalesInvoiceItems_Quantity", "8")]
hcode = hl(code)
for key, n in marks:
    hkey = hl(key)
    hcode = hcode.replace(hkey, f"<i>[{n}]</i> " + hkey, 1)
page(BAR + f"""<h2><span class="n">8</span>قراءة سكريبت جدول سطرًا بسطر</h2>
<p>هذا هو الكود الفعلي لجدول <b>بنود فواتير البيع</b> من الملف <span class="ltr">01_CreateSchema.sql</span>. اخترناه لأنه الجدول الوسيط لعلاقة M:M، وفيه كل أنواع القيود.</p>
<div class="g2c" style="grid-template-columns:1.5fr 1fr">
<pre class="sql" style="font-size:9.8px">{hcode}</pre>
<table class="t" style="margin:0"><tbody>
<tr><td class="k">[1]</td><td>المفتاح الأساسي، رقم يُولَّد تلقائيًا <span class="ltr">IDENTITY(1,1)</span>.</td></tr>
<tr><td class="k">[2]</td><td>رقم الفاتورة التي يتبعها البند، وسيصبح مفتاحًا أجنبيًا.</td></tr>
<tr><td class="k">[3]</td><td>الكمية بثلاث خانات عشرية <span class="ltr">DECIMAL(18,3)</span>.</td></tr>
<tr><td class="k">[4]</td><td>الخصم، وقيمته الافتراضية صفر <span class="ltr">DEFAULT 0</span>.</td></tr>
<tr><td class="k">[5]</td><td><b>عمود محسوب</b>: الإجمالي يُحسب تلقائيًا ولا يُكتب يدويًا، فلا يحدث خطأ في الحساب أبدًا.</td></tr>
<tr><td class="k">[6]</td><td>تعريف المفتاح الأساسي باسم واضح <span class="ltr">PK_...</span>.</td></tr>
<tr><td class="k">[7]</td><td>المفتاحان الأجنبيان: للفاتورة وللصنف. هما اللذان يفكان علاقة M:M.</td></tr>
<tr><td class="k">[8]</td><td>قيود CHECK: الكمية &gt; 0، السعر ≥ 0، والخصم لا يزيد عن قيمة البند.</td></tr>
</tbody></table>
</div>
<div class="box tip" style="margin-top:10px"><b>لماذا القيود داخل القاعدة وليست في البرنامج فقط؟</b> لأن القاعدة هي آخر خط دفاع: حتى لو أخطأ البرنامج أو أدخل أحد بيانات من SSMS مباشرة، ترفض SQL Server أي كمية سالبة أو فاتورة لعميل غير موجود.</div>""")

# ---------------------------------------------------------------- 10. script files & order
cust = table_sql("Customers")
page(BAR + f"""<h2><span class="n">9</span>ملفات السكريبت وترتيب التشغيل</h2>
<table class="t"><thead><tr><th>الملف</th><th>ماذا يفعل</th></tr></thead><tbody>
<tr><td class="k c">01_CreateSchema.sql</td><td>ينشئ 14 جدولًا (البيانات الأساسية، المبيعات، المشتريات، المخزون) مع كل المفاتيح والقيود والفهارس.</td></tr>
<tr><td class="k c">02_SchemaV2_UsersAudit.sql</td><td>الإصدار الثاني: جدولا المستخدمين وسجل العمليات، وفهرس فريد يمنع تكرار حركة المخزون لنفس المستند.</td></tr>
<tr><td class="k c">03_LoadCompanyData.sql</td><td>يُدخل بيانات الشركة بأوامر <code>INSERT</code> (2,062 سجلًا) داخل معاملة واحدة.</td></tr>
</tbody></table>
<div class="box warn"><b>الترتيب مهم:</b> الجدول «الأب» يُنشأ قبل «الابن». مثلًا <code>Customers</code> قبل <code>SalesInvoices</code>، لأن المفتاح الأجنبي لا يُنشأ إلا إذا كان الجدول الذي يشير إليه موجودًا. ونفس الشيء عند إدخال البيانات.</div>
<h3>مثال: جدول العملاء كما في السكريبت</h3>
<pre class="sql">{hl(cust)}</pre>
<h3>مزايا أمان في السكريبتات</h3>
<table class="t"><tbody>
<tr><td class="k c">BEGIN TRANSACTION</td><td>كل الأوامر تنجح معًا أو تُلغى معًا؛ لا تبقى القاعدة نصف منشأة.</td></tr>
<tr><td class="k c">IF EXISTS ... RETURN</td><td>إعادة تشغيل السكريبت آمنة: إن كانت الجداول موجودة لا يُعيد إنشاءها ولا يحذف شيئًا.</td></tr>
<tr><td class="k c">SchemaVersion</td><td>جدول يسجل رقم إصدار القاعدة (1 ثم 2)، فيعرف كل سكريبت هل نُفذ من قبل.</td></tr>
</tbody></table>
<div class="box note">على أي جهاز جديد لا تحتاج تشغيلها يدويًا: الأمر <code>setup.ps1</code> في المشروع ينشئ القاعدة ويشغّل الملفات الثلاثة بالترتيب.</div>""")

# ---------------------------------------------------------------- 11. queries
Q = [("رصيد كل صنف في المخازن",
      "SELECT p.ProductName,\n       SUM(m.QuantityIn - m.QuantityOut) AS Balance\nFROM StockMovements m\nJOIN Products p ON p.ProductID = m.ProductID\nGROUP BY p.ProductName\nORDER BY Balance DESC;",
      "الرصيد لا يُخزن في جدول الأصناف، بل يُحسب من الحركات: مجموع الوارد − مجموع المنصرف. <code>JOIN</code> يجلب اسم الصنف، و<code>GROUP BY</code> يجمع لكل صنف."),
     ("فواتير البيع مع اسم العميل",
      "SELECT i.InvoiceNumber, i.InvoiceDate,\n       c.CustomerName, i.TotalAmount\nFROM SalesInvoices i\nJOIN Customers c ON c.CustomerID = i.CustomerID\nWHERE i.Status = N'Posted';",
      "الربط بين الجدولين يتم عن طريق المفتاح الأجنبي <code>CustomerID</code>، وهذا هو فائدة العلاقة 1:M عمليًا."),
     ("إجمالي المبيعات لكل شهر",
      "SELECT MONTH(InvoiceDate) AS [Month],\n       COUNT(*) AS Invoices,\n       SUM(TotalAmount) AS Sales\nFROM SalesInvoices\nWHERE Status = N'Posted'\nGROUP BY MONTH(InvoiceDate)\nORDER BY [Month];",
      "دوال التجميع <code>COUNT</code> و<code>SUM</code> مع <code>GROUP BY</code> تعطي ملخصًا شهريًا، وهو أساس تقارير لوحة التحكم."),
     ("المتبقي على كل فاتورة",
      "SELECT i.InvoiceNumber, i.TotalAmount,\n       ISNULL(SUM(r.Amount), 0) AS Paid,\n       i.TotalAmount - ISNULL(SUM(r.Amount), 0) AS Remaining\nFROM SalesInvoices i\nLEFT JOIN SalesReceipts r ON r.SalesInvoiceID = i.SalesInvoiceID\nGROUP BY i.InvoiceNumber, i.TotalAmount;",
      "<code>LEFT JOIN</code> يُظهر الفاتورة حتى لو لم يُدفع منها شيء، و<code>ISNULL</code> يحوّل الفراغ إلى صفر.")]
qhtml = "".join(f'<h3>{i}) {t}</h3><div class="g2c"><pre class="sql">{hl(c)}</pre><p style="margin:0">{d}</p></div>' for i, (t, c, d) in enumerate(Q, 1))
page(BAR + f"""<h2><span class="n">10</span>استعلامات SELECT أساسية على القاعدة</h2>
<p>بعد إنشاء الجداول وإدخال البيانات، نستخرج المعلومات بأمر <code>SELECT</code>. هذه أربعة استعلامات حقيقية يمكن تشغيلها في SSMS على قاعدة <span class="ltr">SalesInventoryDB</span>:</p>
{qhtml}""")

# ---------------------------------------------------------------- 12. Q&A
QA = [("ما الفرق بين ERD و ERS؟", "الـ ERD رسم مفاهيمي للكيانات والعلاقات بالرموز (مستطيل، بيضاوي، معيّن). الـ ERS هو التصميم المنطقي: جداول بحقولها ومفاتيحها الأساسية والأجنبية، جاهز للتحويل إلى SQL."),
      ("لماذا لا يوجد عمود «الرصيد» في جدول الأصناف؟", "لأن الرصيد يتغير مع كل عملية. نحسبه دائمًا من حركات المخزون (الوارد − المنصرف)، فيكون صحيحًا دائمًا وله مصدر لكل تغيير."),
      ("كيف نُفذت علاقة M:M بين الفواتير والأصناف؟", "بجدول وسيط (بنود الفاتورة) فيه مفتاحان أجنبيان: رقم الفاتورة ورقم الصنف، ومعهما صفات العلاقة: الكمية والسعر والخصم."),
      ("أين يوضع المفتاح الأجنبي في علاقة 1:M؟", "في جدول طرف الـ M. مثلًا CustomerID داخل SalesInvoices، لأن الفاتورة لها عميل واحد."),
      ("ما فائدة قيد CHECK؟ اذكر مثالًا.", "يمنع إدخال قيمة غير منطقية. مثل CHECK (Quantity > 0) فلا تُقبل كمية صفر أو سالبة."),
      ("ما الفرق بين PRIMARY KEY و UNIQUE؟", "كلاهما يمنع التكرار، لكن المفتاح الأساسي واحد فقط لكل جدول ولا يقبل NULL. أما UNIQUE فيمكن وضعه على أكثر من عمود، مثل رمز العميل ورقم الفاتورة."),
      ("لماذا استخدمت NVARCHAR وليس VARCHAR؟", "لأن NVARCHAR يخزن الحروف العربية بشكل صحيح (Unicode)، وأسماء الأصناف والعملاء عندنا بالعربي."),
      ("ماذا يحدث لو فشل أمر في منتصف السكريبت؟", "كل السكريبت داخل BEGIN TRANSACTION، فيُلغى كل ما قبله ولا تبقى القاعدة في حالة ناقصة."),
      ("هل توجد علاقة 1:1 في المشروع؟", "لا. كل الكيانات ترتبط بعلاقات 1:M، ومعها علاقتا M:M مفكوكتان بالبنود.")]
page(BAR + """<h2><span class="n">11</span>أسئلة متوقعة في المناقشة</h2>
<dl class="qa">""" + "".join(f"<dt>{q}</dt><dd>{a}</dd>" for q, a in QA) + """</dl>
<div class="box tip" style="margin-top:12px"><b>نصيحة للمناقشة:</b> افتح الـ ERS وأشر إلى أي خط ملوّن، واشرح: «هذا مفتاح أجنبي في جدول ... يشير إلى المفتاح الأساسي في جدول ...، والعلاقة واحد لمتعدد لأن ...».</div>""")

# ---------------------------------------------------------------- write
out = []
for i, (body, land) in enumerate(pages):
    out.append(f'<section class="page{" land" if land else ""}"><div class="frame"></div>{body}'
               f'<div class="foot"><span>SALESFLOW ERP · شرح قاعدة البيانات</span><span>إعداد: م. محمد أحمد منسي</span><span>صفحة {i + 1}</span></div></section>')
BIDI = re.compile(r"(?<![\w:])([1M] ?: ?[1M])(?![\w:])")
out = [re.sub(r"(<pre.*?</pre>|<svg.*?</svg>)|" + BIDI.pattern, lambda m: m.group(1) or f'<span class="ltr">{m.group(2)}</span>', o, flags=re.S) for o in out]
doc = f'<!DOCTYPE html><html lang="ar" dir="rtl"><head><meta charset="utf-8"><title>شرح قاعدة البيانات - SALESFLOW ERP</title><style>{CSS}</style></head><body>{"".join(out)}</body></html>'
(ROOT / "DB_Explained.html").write_text(doc, encoding="utf-8")
print(f"pages: {len(pages)}")
