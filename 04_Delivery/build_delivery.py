"""
مستند تسليم مشروع قواعد البيانات 1 - SALESFLOW ERP (عربي بالكامل، من اليمين لليسار، 15 صفحة أو أقل).

Follows the course reference layout (طريقة تسليم مشروع DB): cover, intro, objects & fields, data inside
each table, ERD, ERS, SQL script, practical part. Every table, field, key and row is read live from
SalesInventoryDB. Output: Delivery_Document.html, printed to PDF with Edge.
Usage: python build_delivery.py
"""
import base64, html, re, subprocess, pathlib

ROOT = pathlib.Path(__file__).resolve().parent
IMG = ROOT.parent / "02_Application" / "SalesInventory.Web" / "wwwroot" / "images"
E = html.escape


def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "localhost", "-d", "SalesInventoryDB", "-E", "-C", "-W", "-h", "-1", "-s", "\t",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True, encoding="utf-8").stdout
    return [l.split("\t") for l in out.splitlines() if l.strip()]


def b64(path, mime):
    return f"data:{mime};base64," + base64.b64encode(pathlib.Path(path).read_bytes()).decode()


# ------------------------------------------------------------------ Arabic names
T_AR = {"Categories": "التصنيفات", "Units": "وحدات القياس", "Products": "الأصناف", "Warehouses": "المخازن", "Customers": "العملاء",
        "Suppliers": "الموردون", "SalesInvoices": "فواتير البيع", "SalesInvoiceItems": "بنود فواتير البيع", "SalesReceipts": "مقبوضات العملاء",
        "PurchaseInvoices": "فواتير الشراء", "PurchaseInvoiceItems": "بنود فواتير الشراء", "PurchasePayments": "مدفوعات الموردين",
        "StockMovements": "حركات المخزون", "AppUsers": "المستخدمون", "AuditLogs": "سجل العمليات", "SchemaVersion": "إصدار القاعدة"}
C_AR = {
    "CategoryID": "كود التصنيف", "CategoryCode": "رمز التصنيف", "CategoryName": "اسم التصنيف", "Description": "الوصف",
    "IsActive": "نشط", "CreatedAt": "تاريخ الإنشاء", "UnitID": "كود الوحدة", "UnitCode": "رمز الوحدة", "UnitName": "اسم الوحدة",
    "UnitSymbol": "اختصار الوحدة", "ProductID": "كود الصنف", "ProductCode": "رمز الصنف", "ProductName": "اسم الصنف",
    "Barcode": "الباركود", "PurchasePrice": "سعر الشراء", "SalePrice": "سعر البيع", "MinimumStock": "حد الطلب",
    "WarehouseID": "كود المخزن", "WarehouseCode": "رمز المخزن", "WarehouseName": "اسم المخزن", "Location": "الموقع",
    "CustomerID": "كود العميل", "CustomerCode": "رمز العميل", "CustomerName": "اسم العميل", "Phone": "الهاتف",
    "Email": "البريد الإلكتروني", "Address": "العنوان", "OpeningBalance": "الرصيد الافتتاحي", "SupplierID": "كود المورد",
    "SupplierCode": "رمز المورد", "SupplierName": "اسم المورد", "SalesInvoiceID": "كود فاتورة البيع", "InvoiceNumber": "رقم الفاتورة",
    "InvoiceDate": "تاريخ الفاتورة", "SubTotal": "إجمالي البنود", "DiscountAmount": "الخصم", "TaxAmount": "الضريبة",
    "TotalAmount": "الإجمالي", "Status": "الحالة", "Notes": "ملاحظات", "SalesInvoiceItemID": "كود البند", "Quantity": "الكمية",
    "UnitPrice": "سعر الوحدة", "LineTotal": "إجمالي البند", "SalesReceiptID": "كود سند القبض", "ReceiptNumber": "رقم السند",
    "ReceiptDate": "تاريخ القبض", "Amount": "المبلغ", "PaymentMethod": "طريقة الدفع", "PurchaseInvoiceID": "كود فاتورة الشراء",
    "PurchaseInvoiceItemID": "كود البند", "PurchasePaymentID": "كود سند الصرف", "PaymentNumber": "رقم السند",
    "PaymentDate": "تاريخ الدفع", "StockMovementID": "كود الحركة", "MovementDate": "تاريخ الحركة", "MovementType": "نوع الحركة",
    "QuantityIn": "الوارد", "QuantityOut": "المنصرف", "ReferenceType": "نوع المستند", "ReferenceID": "رقم المستند",
    "UserID": "كود المستخدم", "UserName": "اسم الدخول", "FullName": "الاسم الكامل", "PasswordHash": "كلمة المرور (مشفرة)",
    "Role": "الدور", "LastLoginAt": "آخر دخول", "AuditLogID": "كود السجل", "Action": "العملية", "EntityName": "الجدول",
    "EntityID": "رقم السجل", "Details": "التفاصيل", "VersionNumber": "رقم الإصدار", "VersionName": "اسم الإصدار",
    "InstalledAt": "تاريخ التثبيت"}
V_AR = {"Posted": "مرحّلة", "Draft": "مسودة", "Cancelled": "ملغاة", "Cash": "نقدي", "Card": "بطاقة", "BankTransfer": "تحويل بنكي",
        "Other": "أخرى", "Purchase": "شراء", "Sale": "بيع", "Opening": "رصيد افتتاحي", "AdjustmentIn": "تسوية بالزيادة",
        "AdjustmentOut": "تسوية بالعجز", "SalesReturn": "مرتجع بيع", "PurchaseReturn": "مرتجع شراء", "PurchaseInvoice": "فاتورة شراء",
        "SalesInvoice": "فاتورة بيع", "Administrator": "مدير النظام", "SalesManager": "مدير المبيعات", "InventoryManager": "أمين المخازن",
        "Accountant": "محاسب", "PurchasingManager": "مدير المشتريات", "Viewer": "مشاهد", "SalesEmployee": "موظف مبيعات",
        "Login": "تسجيل دخول", "Create": "إنشاء", "Post": "ترحيل", "Receipt": "سند قبض", "Payment": "سند صرف"}

ORDER = ["Categories", "Units", "Products", "Warehouses", "Customers", "Suppliers", "SalesInvoices", "SalesInvoiceItems",
         "SalesReceipts", "PurchaseInvoices", "PurchaseInvoiceItems", "PurchasePayments", "StockMovements",
         "AppUsers", "AuditLogs", "SchemaVersion"]

# ------------------------------------------------------------------ schema from the database
cols = {}
for t, c, typ, ln, prec, scale, nullable, ident in sql("""
    SELECT t.name, c.name, ty.name, c.max_length, c.precision, c.scale, c.is_nullable, c.is_identity
    FROM sys.tables t JOIN sys.columns c ON c.object_id=t.object_id JOIN sys.types ty ON ty.user_type_id=c.user_type_id
    ORDER BY t.name, c.column_id"""):
    if typ in ("nvarchar", "varchar"):
        typ += f"({'MAX' if ln == '-1' else int(ln) // (2 if typ == 'nvarchar' else 1)})"
    elif typ == "decimal":
        typ += f"({prec},{scale})"
    cols.setdefault(t, []).append({"name": c, "type": typ.upper(), "null": nullable == "1", "ident": ident == "1"})
pks = {(t, c) for t, c in sql("""SELECT t.name, c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
    JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id JOIN sys.tables t ON t.object_id=i.object_id WHERE i.is_primary_key=1""")}
fks = {(t, c): (rt, rc) for t, c, rt, rc in sql("""SELECT tp.name, cp.name, tr.name, cr.name FROM sys.foreign_key_columns fk
    JOIN sys.tables tp ON tp.object_id=fk.parent_object_id JOIN sys.columns cp ON cp.object_id=fk.parent_object_id AND cp.column_id=fk.parent_column_id
    JOIN sys.tables tr ON tr.object_id=fk.referenced_object_id JOIN sys.columns cr ON cr.object_id=fk.referenced_object_id AND cr.column_id=fk.referenced_column_id""")}
uniq = {}
for t, ix, c in sql("""SELECT t.name, i.name, c.name FROM sys.indexes i JOIN sys.index_columns ic ON ic.object_id=i.object_id AND ic.index_id=i.index_id
    JOIN sys.columns c ON c.object_id=ic.object_id AND c.column_id=ic.column_id JOIN sys.tables t ON t.object_id=i.object_id
    WHERE i.is_unique_constraint=1 ORDER BY t.name, i.name, ic.key_ordinal"""):
    uniq.setdefault(t, {}).setdefault(ix, []).append(c)
checks = {}
for t, name, d in sql("SELECT t.name, k.name, k.definition FROM sys.check_constraints k JOIN sys.tables t ON t.object_id=k.parent_object_id ORDER BY t.name, k.name"):
    checks.setdefault(t, []).append((name, d))
computed = {(t, c): d for t, c, d in sql("SELECT t.name, c.name, c.definition FROM sys.computed_columns c JOIN sys.tables t ON t.object_id=c.object_id")}
counts = {t: int(n) for t, n in sql("SELECT t.name, SUM(p.rows) FROM sys.tables t JOIN sys.partitions p ON p.object_id=t.object_id AND p.index_id IN (0,1) GROUP BY t.name")}
ORDER = [t for t in ORDER if t in cols]
missing = sorted({c["name"] for t in ORDER for c in cols[t]} - set(C_AR))
if missing:
    print("WARNING: no Arabic name for", missing)
ar = lambda c: C_AR.get(c, c)


def fmt(col, v):
    v = v.strip()
    if v == "NULL" or v == "":
        return "—"
    if col == "IsActive":
        return "نعم" if v == "1" else "لا"
    if re.fullmatch(r"\d{4}-\d{2}-\d{2}( .*)?", v):
        y, m, d = v[:10].split("-")
        return f"{d}/{m}/{y}"
    if re.fullmatch(r"-?\d*\.\d+", v):
        x = float(v)
        return f"{x:,.0f}" if col in ("Quantity", "QuantityIn", "QuantityOut", "MinimumStock") else f"{x:,.2f}"
    return V_AR.get(v, v)


# ------------------------------------------------------------------ sample data (3 rows, like the reference)
SAMPLE = {
    "Categories": (["CategoryID", "CategoryCode", "CategoryName", "Description"], ""),
    "Units": (["UnitID", "UnitCode", "UnitName", "UnitSymbol"], ""),
    "Products": (["ProductID", "ProductCode", "ProductName", "CategoryID", "UnitID", "PurchasePrice", "SalePrice"], ""),
    "Warehouses": (["WarehouseID", "WarehouseCode", "WarehouseName", "Location"], ""),
    "Customers": (["CustomerID", "CustomerCode", "CustomerName", "Phone", "OpeningBalance"], "WHERE CustomerID>1"),
    "Suppliers": (["SupplierID", "SupplierCode", "SupplierName", "Phone", "OpeningBalance"], ""),
    "SalesInvoices": (["SalesInvoiceID", "InvoiceNumber", "CustomerID", "WarehouseID", "InvoiceDate", "TotalAmount", "Status"], ""),
    "SalesInvoiceItems": (["SalesInvoiceItemID", "SalesInvoiceID", "ProductID", "Quantity", "UnitPrice", "LineTotal"], ""),
    "SalesReceipts": (["SalesReceiptID", "ReceiptNumber", "SalesInvoiceID", "ReceiptDate", "Amount", "PaymentMethod"], ""),
    "PurchaseInvoices": (["PurchaseInvoiceID", "InvoiceNumber", "SupplierID", "WarehouseID", "InvoiceDate", "TotalAmount", "Status"], ""),
    "PurchaseInvoiceItems": (["PurchaseInvoiceItemID", "PurchaseInvoiceID", "ProductID", "Quantity", "UnitPrice", "LineTotal"], ""),
    "PurchasePayments": (["PurchasePaymentID", "PaymentNumber", "PurchaseInvoiceID", "PaymentDate", "Amount", "PaymentMethod"], ""),
    "StockMovements": (["StockMovementID", "ProductID", "WarehouseID", "MovementDate", "MovementType", "QuantityIn", "QuantityOut"], ""),
    "AppUsers": (["UserID", "UserName", "FullName", "Role"], ""),
    "AuditLogs": (["AuditLogID", "UserName", "Action", "EntityName", "EntityID", "CreatedAt"], "WHERE Action='Post'"),
    "SchemaVersion": (["VersionNumber", "VersionName", "InstalledAt"], ""),
}


def data_block(t):
    cs, where = SAMPLE[t]
    rows = sql(f"SELECT TOP 3 {', '.join(cs)} FROM {t} {where} ORDER BY 1")
    head = "".join(f"<th>{ar(c)}</th>" for c in cs)
    body = "".join("<tr>" + "".join(f"<td>{E(fmt(c, v))}</td>" for c, v in zip(cs, r)) + "</tr>" for r in rows)
    return (f'<div class="dblock"><div class="vlab">جدول {T_AR[t]}</div><div class="dwrap"><table class="data">'
            f'<thead><tr>{head}</tr></thead><tbody>{body}</tbody></table>'
            f'<div class="dcap">{t} · عدد السجلات في القاعدة: {counts.get(t, 0):,}</div></div></div>')


# ------------------------------------------------------------------ ERD (Chen notation, Arabic)
def erd_svg():
    ent = {"Categories": (200, 115), "Units": (920, 115), "Products": (560, 300), "Customers": (110, 300), "Suppliers": (1010, 300),
           "SalesInvoices": (230, 470), "PurchaseInvoices": (890, 470), "StockMovements": (560, 470), "Warehouses": (560, 665),
           "SalesReceipts": (230, 665), "PurchasePayments": (890, 665)}
    tint = {"Categories": "#ede9fe", "Units": "#ede9fe", "Products": "#dbeafe", "Customers": "#dcfce7", "Suppliers": "#fef3c7",
            "SalesInvoices": "#dcfce7", "PurchaseInvoices": "#fef3c7", "StockMovements": "#dbeafe", "Warehouses": "#e0f2fe",
            "SalesReceipts": "#dcfce7", "PurchasePayments": "#fef3c7"}
    rel = [("Categories", "1", "Products", "M", 380, 207, "ينتمي"), ("Units", "1", "Products", "M", 740, 207, "يُقاس بـ"),
           ("Customers", "1", "SalesInvoices", "M", 165, 385, "يشتري"), ("Suppliers", "1", "PurchaseInvoices", "M", 955, 385, "يورّد"),
           ("Products", "M", "SalesInvoices", "M", 395, 385, "بند بيع"), ("Products", "M", "PurchaseInvoices", "M", 725, 385, "بند شراء"),
           ("Products", "1", "StockMovements", "M", 560, 385, "يتحرك"), ("Warehouses", "1", "StockMovements", "M", 560, 567, "يحتوي"),
           ("SalesInvoices", "1", "SalesReceipts", "M", 230, 567, "يُحصَّل"), ("PurchaseInvoices", "1", "PurchasePayments", "M", 890, 567, "يُسدَّد"),
           ("Warehouses", "1", "SalesInvoices", "M", 400, 612, "يصرف"), ("Warehouses", "1", "PurchaseInvoices", "M", 720, 612, "يستلم")]
    attrs = {"Categories": [(200, 48, "كود التصنيف", 1), (75, 75, "اسم التصنيف", 0), (330, 62, "الوصف", 0)],
             "Units": [(920, 48, "كود الوحدة", 1), (1045, 75, "اسم الوحدة", 0), (790, 62, "الاختصار", 0)],
             "Products": [(560, 236, "كود الصنف", 1), (425, 290, "اسم الصنف", 0), (695, 290, "سعر البيع", 0)],
             "Customers": [(50, 238, "كود العميل", 1), (172, 238, "اسم العميل", 0)],
             "Suppliers": [(1070, 238, "كود المورد", 1), (948, 238, "اسم المورد", 0)],
             "SalesInvoices": [(82, 446, "كود الفاتورة", 1), (82, 500, "الإجمالي", 0)],
             "PurchaseInvoices": [(1038, 446, "كود الفاتورة", 1), (1038, 500, "الإجمالي", 0)],
             "StockMovements": [(445, 515, "كود الحركة", 1), (675, 515, "الوارد / المنصرف", 0)],
             "Warehouses": [(465, 728, "كود المخزن", 1), (655, 728, "اسم المخزن", 0)],
             "SalesReceipts": [(82, 643, "كود السند", 1), (82, 700, "المبلغ", 0)],
             "PurchasePayments": [(1038, 643, "كود السند", 1), (1038, 700, "المبلغ", 0)]}
    W, H = 136, 46
    o = ['<svg viewBox="0 0 1120 760" class="erd" xmlns="http://www.w3.org/2000/svg">']
    for e, lst in attrs.items():
        ex, ey = ent[e]
        o += [f'<line x1="{ex}" y1="{ey}" x2="{ax}" y2="{ay}" class="al"/>' for ax, ay, _, _ in lst]
    for a, ca, b, cb, dx, dy, _ in rel:
        for e, card in ((a, ca), (b, cb)):
            ex, ey = ent[e]
            o.append(f'<line x1="{dx}" y1="{dy}" x2="{ex}" y2="{ey}" class="rl"/>')
            o.append(f'<text x="{dx + (ex - dx) * .55:.0f}" y="{dy + (ey - dy) * .55 - 4:.0f}" class="card">{card}</text>')
    for a, ca, b, cb, dx, dy, lab in rel:
        o.append(f'<polygon points="{dx},{dy - 22} {dx + 46},{dy} {dx},{dy + 22} {dx - 46},{dy}" class="dia"/>')
        o.append(f'<text x="{dx}" y="{dy + 4}" class="dt">{lab}</text>')
    for e, lst in attrs.items():
        for ax, ay, txt, pk in lst:
            o.append(f'<ellipse cx="{ax}" cy="{ay}" rx="{max(46, len(txt) * 4.6 + 12):.0f}" ry="15" fill="{tint[e]}" class="at"/>')
            o.append(f'<text x="{ax}" y="{ay + 4}" class="att{" pkt" if pk else ""}">{txt}</text>')
    for e, (x, y) in ent.items():
        o.append(f'<rect x="{x - W / 2}" y="{y - H / 2}" width="{W}" height="{H}" rx="3" class="en"/>')
        o.append(f'<text x="{x}" y="{y - 2}" class="et">{T_AR[e]}</text><text x="{x}" y="{y + 14}" class="et2">{e}</text>')
    o.append("</svg>")
    return "".join(o)


# ------------------------------------------------------------------ ERS (Arabic column names, P.K / F.K)
def ers_svg():
    W, RH, HH, PITCH, X0 = 150, 15, 34, 185, 12
    layout = [["Suppliers", "PurchasePayments"], ["PurchaseInvoices", "PurchaseInvoiceItems"], ["Warehouses", "StockMovements"],
              ["Categories", "Units", "Products"], ["SalesInvoices", "SalesInvoiceItems"], ["Customers", "SalesReceipts"]]  # read right to left
    pos, colof, bottom = {}, {}, 0
    for ci, stack in enumerate(layout):
        y = 6
        for t in stack:
            pos[t] = (X0 + ci * PITCH, y); colof[t] = ci
            y += HH + RH * len(cols[t]) + 16
        bottom = max(bottom, y)
    corridor = bottom + 2
    ay = corridor + 22
    for i, t in enumerate(["SchemaVersion", "AuditLogs", "AppUsers"]):
        pos[t] = (X0 + (5 - i) * PITCH, ay); colof[t] = 5 - i
    height = ay + HH + RH * max(len(cols[t]) for t in ("AppUsers", "AuditLogs", "SchemaVersion")) + 6
    rowy, boxes = {}, []
    for t, (x, y) in pos.items():
        b = [f'<rect x="{x}" y="{y}" width="{W}" height="{HH + RH * len(cols[t])}" class="tb"/>',
             f'<rect x="{x}" y="{y}" width="{W}" height="{HH}" class="th"/>',
             f'<text x="{x + W / 2}" y="{y + 15}" class="tht">{T_AR[t]}</text><text x="{x + W / 2}" y="{y + 28}" class="tht2">{t}</text>']
        for i, c in enumerate(cols[t]):
            ry = y + HH + RH * i
            k = (t, c["name"]); rowy[k] = ry + RH / 2
            cls = "pkc" if k in pks else ("fkc" if k in fks else "")
            if cls:
                b.append(f'<rect x="{x}" y="{ry}" width="{W}" height="{RH}" class="{cls}"/>')
            b.append(f'<text x="{x + W - 5}" y="{ry + 11}" class="cn">{ar(c["name"])}</text>')
            tag = "P.K" if k in pks else ("F.K" if k in fks else "")
            if tag:
                b.append(f'<text x="{x + 5}" y="{ry + 11}" class="ck">{tag}</text>')
            b.append(f'<line x1="{x}" y1="{ry}" x2="{x + W}" y2="{ry}" class="rowl"/>')
        boxes.append("".join(b))
    left = lambda c: X0 + c * PITCH
    right = lambda c: X0 + c * PITCH + W
    gap = lambda a, b: (right(min(a, b)) + left(max(a, b))) / 2 if a != b else left(a) - (PITCH - W) / 2
    used = {}

    def lane(key):
        n = used.get(key, 0); used[key] = n + 1
        return (n % 6 - 2.5) * 4.5
    pal = ["#0d9488", "#1e5bd8", "#b45309", "#7c3aed", "#be123c", "#0369a1", "#4d7c0f"]
    lines = []
    for i, ((t, c), (rt, rc)) in enumerate(sorted(fks.items())):
        cs, ct = colof[t], colof[rt]
        fy, py = rowy[(t, c)], rowy[(rt, rc)]
        col = pal[i % len(pal)]
        if cs == ct:
            g = gap(cs, cs) + lane(("g", cs, cs)); pts = [(left(cs), fy), (g, fy), (g, py), (left(ct), py)]
        elif abs(cs - ct) == 1:
            g = gap(cs, ct) + lane(("g", min(cs, ct)))
            pts = [(right(cs) if ct > cs else left(cs), fy), (g, fy), (g, py), (left(ct) if ct > cs else right(ct), py)]
        else:
            st = 1 if ct > cs else -1
            g1 = gap(cs, cs + st) + lane(("g", min(cs, cs + st))); g2 = gap(ct - st, ct) + lane(("g", min(ct, ct - st)))
            yc = corridor + lane(("corr",))
            pts = [(right(cs) if st > 0 else left(cs), fy), (g1, fy), (g1, yc), (g2, yc), (g2, py), (left(ct) if st > 0 else right(ct), py)]
        d = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts)
        lines.append(f'<path d="{d}" class="fk" stroke="{col}"/><circle cx="{pts[-1][0]}" cy="{pts[-1][1]}" r="3" fill="{col}"/>')
    return f'<svg viewBox="0 0 1120 {height:.0f}" class="ers" xmlns="http://www.w3.org/2000/svg">' + "".join(lines + boxes) + "</svg>"


# ------------------------------------------------------------------ compact SQL script, generated from the live schema
def ddl(t):
    body = []
    for c in cols[t]:
        k = (t, c["name"])
        if k in computed:
            body.append(f"    {c['name']} <b>AS</b> {E(computed[k])} <b>PERSISTED</b>")
            continue
        body.append(f"    {c['name']} {c['type']}" + (" <b>IDENTITY</b>(1,1)" if c["ident"] else "") + (" <b>NULL</b>" if c["null"] else " <b>NOT NULL</b>"))
    pk = [c["name"] for c in cols[t] if (t, c["name"]) in pks]
    body.append(f"    <b>CONSTRAINT</b> PK_{t} <b>PRIMARY KEY</b> ({', '.join(pk)})")
    for ix, cs in uniq.get(t, {}).items():
        body.append(f"    <b>CONSTRAINT</b> {ix} <b>UNIQUE</b> ({', '.join(cs)})")
    for (tt, c), (rt, rc) in sorted(fks.items()):
        if tt == t:
            body.append(f"    <b>FOREIGN KEY</b> ({c}) <b>REFERENCES</b> dbo.{rt}({rc})")
    for name, d in checks.get(t, []):
        body.append(f"    <b>CONSTRAINT</b> {name} <b>CHECK</b> {E(d)}")
    return "\n".join([f"<b>CREATE TABLE</b> dbo.{t} (", ",\n".join(body), ");", "<b>GO</b>"])


# ------------------------------------------------------------------ page assembly
logo = b64(IMG / "logo.svg", "image/svg+xml")
photo = b64(IMG / "engineer-portrait.jpg", "image/jpeg")
shot = lambda n: b64(ROOT / "screenshots" / n, "image/png" if n.endswith(".png") else "image/jpeg")
total_cols = sum(len(cols[t]) for t in ORDER)
rows_total = sum(counts.get(t, 0) for t in ORDER)

CSS = """
@page { size: A4; margin: 0; }
@page land { size: A4 landscape; margin: 0; }
:root { --navy:#0f2a5c; --blue:#1e5bd8; --teal:#0d9488; --sky:#eaf1fd; --peach:#fde4cf; --ink:#1d2939; --muted:#667085; }
* { box-sizing: border-box; }
body { margin:0; font-family:"Segoe UI", Tahoma, Arial, sans-serif; color:var(--ink); font-size:13px; line-height:1.7;
       direction:rtl; -webkit-print-color-adjust:exact; print-color-adjust:exact; }
.page { width:210mm; height:297mm; padding:14mm 15mm 13mm; position:relative; page-break-after:always; overflow:hidden; }
.page.land { page:land; width:297mm; height:210mm; padding:11mm 13mm 10mm; }
.frame { position:absolute; inset:7mm; border:2.5px dotted var(--teal); border-radius:3px; }
.foot { position:absolute; bottom:9.5mm; left:15mm; right:15mm; display:flex; justify-content:space-between; font-size:9.5px; color:var(--muted); }
.bar { display:flex; justify-content:space-between; align-items:center; background:var(--navy); color:#fff; font-weight:800; font-size:16px; padding:6px 14px; border-radius:3px; border-bottom:3px solid var(--teal); }
.bar2 { font-size:13px; letter-spacing:1px; color:#9fe3da; }
h2 { color:var(--navy); font-size:17px; margin:10px 0 8px; }
h2 .n { color:var(--teal); }
.sub { background:#fff4d6; border:1px solid #f0d58c; text-align:center; font-weight:800; color:var(--navy); padding:4px; border-radius:3px; margin:8px 0 6px; }
.ex { font-weight:700; margin:4px 0 6px; }
.ltr { direction:ltr; unicode-bidi:isolate; }
.cov-head { display:flex; justify-content:space-between; align-items:center; border-bottom:3px solid var(--navy); padding-bottom:10px; margin:14px 0 6px; }
.brand { display:flex; align-items:center; gap:12px; } .brand img { width:58px; height:58px; }
.brand b { font-size:24px; color:var(--navy); direction:ltr; display:inline-block; } .brand b span { color:var(--teal); }
.cov-title { text-align:center; margin:22px 0 16px; } .cov-title h1 { font-size:28px; color:var(--navy); margin:0; }
.cov-title p { margin:4px 0 0; color:var(--muted); font-size:14px; }
table.reg { width:100%; border-collapse:collapse; font-size:14px; }
.reg td { border:1px solid #b9c3d3; padding:9px 12px; height:38px; } .reg td.k { background:var(--sky); width:32%; font-weight:700; color:var(--navy); }
.idc { display:flex; gap:18px; align-items:center; background:#e6f6f4; border:1px solid #9fdcd4; border-radius:8px; padding:12px 16px; margin-top:18px; }
.idc img { width:112px; height:140px; object-fit:cover; border:2px solid var(--navy); border-radius:6px; }
.idc .nm { font-size:19px; font-weight:800; color:var(--navy); }
.intro p { text-align:justify; margin:0 0 9px; font-size:14px; }
.kpis { display:grid; grid-template-columns:repeat(4,1fr); gap:8px; margin:12px 0; }
.kpis div { background:var(--sky); border-radius:6px; padding:8px; text-align:center; } .kpis b { display:block; font-size:21px; color:var(--blue); }
ul { margin:4px 0; padding-inline-start:20px; } li { margin-bottom:3px; }
ul.two { columns:2; }
table.fld { width:100%; border-collapse:collapse; font-size:10.6px; }
.fld caption { background:#ffeb3b; font-weight:800; font-size:14px; padding:5px; border:1px solid #222; border-bottom:0; color:#111; }
.fld th { background:#f2f2f2; border:1px solid #222; padding:4px; font-size:12px; }
.fld td { border:1px solid #222; padding:3px 4px; text-align:center; }
.fld td.tn { font-weight:800; background:#fafafa; width:15%; font-size:11.5px; }
.fld td.pk { background:#fde68a; font-weight:700; } .fld td.fk { background:#c7f0ea; }
.legend { font-size:10.5px; color:var(--muted); margin-top:5px; } .legend i { display:inline-block; width:12px; height:10px; border:1px solid #999; margin:0 4px -1px; }
.dblock { display:flex; align-items:flex-start; gap:8px; margin:0 0 10px; page-break-inside:avoid; }
.vlab { writing-mode:vertical-rl; font-weight:800; color:var(--navy); font-size:12.5px; padding-top:4px; white-space:nowrap; }
.dwrap { flex:1; min-width:0; }
table.data { width:100%; border-collapse:collapse; font-size:10.6px; }
.data th { background:var(--peach); border:1px solid #333; padding:4px 5px; font-weight:800; }
.data td { border:1px solid #333; padding:3px 5px; text-align:center; font-weight:600; }
.dcap { font-size:9.5px; color:var(--muted); margin-top:2px; }
.dhead { background:#cfe8f3; border:1px solid #333; text-align:center; font-weight:800; font-size:14px; padding:3px; margin:4px 0 6px; direction:ltr; }
svg { direction:ltr; width:100%; height:auto; display:block; font-family:"Segoe UI", Tahoma, Arial; }
.page.land svg { height:150mm; width:auto; max-width:100%; margin:0 auto; }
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
table.rel { width:100%; border-collapse:collapse; font-size:11.5px; }
.rel th { background:var(--navy); color:#fff; padding:5px; } .rel td { border:1px solid #b9c3d3; padding:4px 7px; }
.note { background:var(--sky); border-inline-start:4px solid var(--blue); padding:7px 10px; border-radius:3px; font-size:12px; margin:8px 0; }
pre.sql { direction:ltr; text-align:left; font-family:Consolas,"Courier New",monospace; font-size:7.9px; line-height:1.3; margin:0;
          white-space:pre-wrap; color:#111; font-weight:600; columns:2; column-gap:14px; column-rule:1px solid #ddd; }
pre.sql b { color:#0f2a5c; }
.shot { margin:0 0 8px; text-align:center; page-break-inside:avoid; }
.shot img { max-width:100%; border:1px solid #c9d2df; border-radius:5px; }
.shot figcaption { font-size:11.5px; font-weight:700; color:var(--navy); margin-top:3px; }
.g2 { display:grid; grid-template-columns:1fr 1fr; gap:10px; } .g2 .shot img { height:58mm; width:100%; object-fit:cover; object-position:top; }
table.steps { width:100%; border-collapse:collapse; font-size:12px; } .steps td { border:1px solid #c9d2df; padding:5px 8px; }
.steps td:first-child { width:24%; background:#f6f8fb; font-weight:700; }
code { font-family:Consolas,monospace; background:#eef2f7; padding:0 4px; border-radius:3px; direction:ltr; unicode-bidi:isolate; }
ul.blue { color:#1e40af; font-weight:700; font-size:13.5px; }
.red { color:#c0262d; }
"""

pages = []


def page(content, land=False):
    pages.append((content, land))


BAR = '<div class="bar"><span>طريقة تسليم مشروع مادة قواعد بيانات 1</span><span class="ltr bar2">SALESFLOW ERP</span></div>'

# 1) cover
page(BAR + f"""
<div class="cov-head"><div class="brand"><img src="{logo}"><div><b>SALES<span>FLOW</span> ERP</b><div style="color:var(--muted)">منظومة إدارة المبيعات والمخازن</div></div></div>
<div style="text-align:left;color:var(--muted);font-size:12px">قاعدة البيانات: <b class="ltr">SalesInventoryDB</b><br><span class="ltr">Microsoft SQL Server</span></div></div>
<h2><span class="n">1-</span> غلاف المشروع (استمارة التسجيل)</h2>
<div class="cov-title"><h1>مشروع قاعدة بيانات منظومة المبيعات والمخازن</h1><p>شركة لبيع وشراء أجهزة الكمبيوتر والإكسسوارات</p></div>
<table class="reg">
<tr><td class="k">اسم الطالب</td><td><b>محمد أحمد منسي</b></td></tr>
<tr><td class="k">رقم الجلوس / الكود</td><td></td></tr>
<tr><td class="k">الفرقة / القسم</td><td></td></tr>
<tr><td class="k">المادة</td><td>قواعد البيانات 1</td></tr>
<tr><td class="k">اسم المشروع</td><td>منظومة SALESFLOW ERP لإدارة المبيعات والمخازن</td></tr>
<tr><td class="k">نظام قواعد البيانات</td><td>Microsoft SQL Server — قاعدة SalesInventoryDB</td></tr>
<tr><td class="k">اسم عضو الهيئة المعاونة</td><td></td></tr>
<tr><td class="k">رقم المعمل</td><td></td></tr>
<tr><td class="k">تاريخ التسليم</td><td></td></tr>
</table>
<div class="idc"><img src="{photo}"><div><div class="nm">م. محمد أحمد منسي</div><div>تصميم قاعدة البيانات وتطوير النظام</div>
<div style="margin-top:8px;color:var(--muted)">{len(ORDER)} جدولًا · {total_cols} حقلًا · {len(fks)} علاقة · {rows_total:,} سجلًا في القاعدة</div></div></div>""")

# 2) introduction
page(BAR + f"""
<h2><span class="n">2-</span> مقدمة عن المشروع</h2>
<div class="intro">
<p>تحتاج أي شركة تجارية إلى معرفة دقيقة بما تشتريه وما تبيعه، وكمية البضاعة الموجودة في كل مخزن، والمبالغ المستحقة لها عند العملاء وعليها للموردين. الاعتماد على الدفاتر أو ملفات Excel المتفرقة يؤدي إلى تكرار البيانات وأخطاء في الأرصدة وصعوبة في إعداد التقارير.</p>
<p>يقدّم هذا المشروع قاعدة بيانات علائقية باسم <b class="ltr">SalesInventoryDB</b> على <b class="ltr">Microsoft SQL Server</b>، صُممت لشركة تعمل في بيع وشراء أجهزة الكمبيوتر والإكسسوارات ولها مخزن رئيسي في القاهرة وفرع في الإسكندرية. تحفظ القاعدة البيانات الأساسية (التصنيفات، الوحدات، الأصناف، المخازن، العملاء، الموردين)، والعمليات اليومية (فواتير البيع والشراء وبنودها، مقبوضات العملاء، مدفوعات الموردين، حركات المخزون)، إلى جانب المستخدمين وسجل العمليات.</p>
<p>أهم قاعدة في التصميم أن <b>رصيد المخزون لا يُكتب كرقم ثابت</b>، بل يُحسب دائمًا من جدول حركات المخزون: <b>الرصيد = مجموع الوارد − مجموع المنصرف</b>. لذلك يكون لكل تغيير في المخزون سبب ومستند. وتحمي القاعدة سلامة البيانات بالمفاتيح الأساسية والأجنبية وقيود <span class="ltr">CHECK</span> و<span class="ltr">UNIQUE</span>، فلا يُقبل سعر أو كمية بالسالب، ولا يتكرر رقم فاتورة.</p>
<p>وفوق القاعدة بُني تطبيق ويب محلي بتقنية <span class="ltr">ASP.NET Core</span> يعمل بالعربية والإنجليزية، ويُرحّل الفواتير داخل معاملات آمنة، ويمنع البيع بأكثر من الرصيد المتاح.</p>
</div>
<div class="kpis"><div><b>{len(ORDER)}</b>جدول</div><div><b>{total_cols}</b>حقل</div><div><b>{len(fks)}</b>علاقة</div><div><b>{rows_total:,}</b>سجل</div></div>
<div class="sub">وحدات المشروع</div>
<ul class="two"><li>الأصناف والتصنيفات ووحدات القياس.</li><li>المخازن وأرصدتها وحركاتها.</li><li>العملاء والموردون والأرصدة الافتتاحية.</li>
<li>فواتير البيع والشراء متعددة البنود.</li><li>مقبوضات العملاء ومدفوعات الموردين.</li><li>المستخدمون والصلاحيات وسجل العمليات.</li></ul>""")

# 3) objects & fields (one page, Arabic, like the reference table)
per_row = 7
rows_html = []
for t in ORDER:
    cs = cols[t]
    chunks = [cs[i:i + per_row] for i in range(0, len(cs), per_row)]
    for j, ch in enumerate(chunks):
        tn = f'<td class="tn" rowspan="{len(chunks)}">{T_AR[t]}</td>' if j == 0 else ""
        cells = "".join(f'<td class="{"pk" if (t, c["name"]) in pks else ("fk" if (t, c["name"]) in fks else "")}">{ar(c["name"])}</td>' for c in ch)
        cells += "<td></td>" * (per_row - len(ch))
        rows_html.append(f"<tr>{tn}{cells}</tr>")
page(BAR + f"""<h2><span class="n">3-</span> تحديد أسماء الكائنات (الجداول) الخاصة بالمشروع وحقولها</h2>
<table class="fld"><caption>قاعدة بيانات منظومة المبيعات والمخازن</caption>
<thead><tr><th>أسماء الجداول</th><th colspan="{per_row}">الحقول (الصفات) — Fields (Attributes)</th></tr></thead><tbody>{''.join(rows_html)}</tbody></table>
<div class="legend"><i style="background:#fde68a"></i>مفتاح أساسي (P.K) <i style="background:#c7f0ea"></i>مفتاح أجنبي (F.K)</div>""")

# 4) data inside each table (3 rows each)
blocks = [data_block(t) for t in ORDER]
for i, grp in enumerate([blocks[0:6], blocks[6:11], blocks[11:]]):
    head = '<h2><span class="n">4-</span> توضيح البيانات داخل كل جدول</h2><div class="ex">أول ثلاثة سجلات من كل جدول كما هي في قاعدة البيانات:</div>' if i == 0 else '<div class="sub">تابع: البيانات داخل الجداول</div>'
    page(BAR + head + "".join(grp))

# 5) ERD
page(f"""<h2><span class="n">5-</span> تصميم Entity Relationship Diagram (ERD)</h2>
<div class="dhead">Entity Relationship Diagram (ERD) &nbsp; &amp; &nbsp; 1. 1-1 &nbsp; &amp; &nbsp; 2. 1-M &nbsp; &amp; &nbsp; 3. M-M</div>{erd_svg()}""", land=True)

# 5b) relationship types
page(BAR + """<h2><span class="n">5-</span> شرح أنواع العلاقات في الـ ERD</h2>
<div class="sub">1) علاقة واحد لواحد <span class="ltr">(1 : 1)</span></div>
<p>لا توجد في التصميم علاقة 1:1، لأن كل كيان مستقل ويرتبط بأكثر من سجل في الكيانات الأخرى. مثال كان يمكن إضافته: <b>مستخدم ↔ ملف موظف</b>؛ وقد حُفظت بيانات المستخدم في جدول واحد لتجنب التكرار.</p>
<div class="sub">2) علاقة واحد لمتعدد <span class="ltr">(1 : M)</span></div>
<table class="rel"><thead><tr><th>الطرف (1)</th><th>الطرف (M)</th><th>المعنى</th></tr></thead><tbody>
<tr><td>التصنيفات</td><td>الأصناف</td><td>التصنيف الواحد يضم أصنافًا كثيرة، والصنف ينتمي لتصنيف واحد.</td></tr>
<tr><td>وحدات القياس</td><td>الأصناف</td><td>الوحدة الواحدة تُستخدم لأصناف كثيرة.</td></tr>
<tr><td>العملاء</td><td>فواتير البيع</td><td>العميل له فواتير كثيرة، والفاتورة لعميل واحد.</td></tr>
<tr><td>الموردون</td><td>فواتير الشراء</td><td>المورد له فواتير شراء كثيرة.</td></tr>
<tr><td>المخازن</td><td>الفواتير وحركات المخزون</td><td>المخزن تُصرف منه وتُستلم إليه فواتير وحركات كثيرة.</td></tr>
<tr><td>فواتير البيع</td><td>مقبوضات العملاء</td><td>الفاتورة تُحصَّل على دفعة أو أكثر.</td></tr>
<tr><td>فواتير الشراء</td><td>مدفوعات الموردين</td><td>فاتورة الشراء تُسدَّد على دفعة أو أكثر.</td></tr>
<tr><td>الأصناف</td><td>حركات المخزون</td><td>الصنف له حركات وارد ومنصرف كثيرة.</td></tr>
</tbody></table>
<div class="sub">3) علاقة متعدد لمتعدد <span class="ltr">(M : M)</span></div>
<p>الفاتورة تحتوي أصنافًا كثيرة، والصنف يظهر في فواتير كثيرة. تُفك هذه العلاقة بجدول وسيط، بنفس فكرة جدول «تسجيل المواد» بين الطالب والمادة في المثال:</p>
<table class="rel"><thead><tr><th>الكيان الأول</th><th>الجدول الوسيط</th><th>الكيان الثاني</th><th>صفات العلاقة</th></tr></thead><tbody>
<tr><td>فواتير البيع (M)</td><td><b>بنود فواتير البيع</b></td><td>الأصناف (M)</td><td>الكمية، سعر الوحدة، الخصم، إجمالي البند</td></tr>
<tr><td>فواتير الشراء (M)</td><td><b>بنود فواتير الشراء</b></td><td>الأصناف (M)</td><td>الكمية، سعر الوحدة، الخصم، إجمالي البند</td></tr>
</tbody></table>
<div class="sub">قيود سلامة البيانات</div>
<ul><li><b class="ltr">UNIQUE</b>: رموز الأصناف والعملاء والموردين والمخازن، والباركود، وأرقام الفواتير والسندات، واسم الدخول.</li>
<li><b class="ltr">CHECK</b>: الأسعار والكميات والمبالغ لا تكون سالبة، والخصم لا يزيد عن الإجمالي، وقيم محددة للحالة وطريقة الدفع ونوع الحركة.</li>
<li><b>حقل محسوب</b>: إجمالي البند = الكمية × سعر الوحدة − الخصم.</li>
<li>جداول المستخدمين وسجل العمليات وإصدار القاعدة جداول إدارية مستقلة.</li></ul>""")

# 6) ERS
page(f"""<h2><span class="n">6-</span> تصميم Entity Relationship Schema (ERS)</h2>
<div class="dhead">Entity Relationship Schema (ERS)</div>{ers_svg()}
<div class="legend" style="text-align:center"><i style="background:#f4c7c3"></i>المفتاح الأساسي P.K &nbsp; <i style="background:#bfe3f0"></i>المفتاح الأجنبي F.K &nbsp; — كل خط يبدأ من F.K وينتهي بنقطة عند P.K في الجدول المرتبط.</div>""", land=True)

# 7) SQL script - like the reference: the code of the main tables, then "and so on"
SQL_TABLES = ["Categories", "Units", "Products", "Customers", "Warehouses", "SalesInvoices", "SalesInvoiceItems", "StockMovements"]
code = "\n\n".join(ddl(t) for t in SQL_TABLES)
page(BAR + f"""<h2><span class="n">7-</span> <span class="ltr">Script SQL</span></h2>
<div class="note">الكود التالي لإنشاء الجداول الرئيسية بمفاتيحها وقيودها كما هي في القاعدة، وهكذا تُكتب باقي الجداول. السكريبت الكامل للجداول الستة عشر في الملفين <span class="ltr">01_Database/SQL_Scripts/01_CreateSchema.sql</span> و<span class="ltr">02_SchemaV2_UsersAudit.sql</span>.</div>
<pre class="sql">{code}</pre>""")

# 8) practical part
page(BAR + f"""<h2><span class="n">8-</span> الجزء العملي — تطبيق SALESFLOW ERP</h2>
<p>تطبيق ويب يعمل على الجهاز المحلي ومتصل مباشرة بقاعدة <b class="ltr">SalesInventoryDB</b>؛ كل الأرقام في الشاشات محسوبة من الجداول السابقة.</p>
<figure class="shot"><img src="{shot('02_dashboard.jpg')}" style="max-height:102mm"><figcaption>لوحة التحكم: إجمالي المبيعات والمشتريات وقيمة المخزون ورسوم بيانية من القاعدة</figcaption></figure>
<div class="g2">
<figure class="shot"><img src="{shot('04_sales_details.jpg')}"><figcaption>تفاصيل فاتورة بيع مع المقبوض والمتبقي</figcaption></figure>
<figure class="shot"><img src="{shot('05_invoice_print.jpg')}"><figcaption>طباعة الفاتورة على ورق A4</figcaption></figure>
</div>""")
page(BAR + f"""<div class="g2" style="margin-top:10px">
<figure class="shot"><img src="{shot('06_stock_card.jpg')}"><figcaption>كارت الصنف: الوارد والمنصرف والرصيد</figcaption></figure>
<figure class="shot"><img src="{shot('07_reports.jpg')}"><figcaption>التقارير مع الطباعة والتصدير إلى Excel</figcaption></figure>
</div>
<div class="sub">تشغيل المشروع</div>
<table class="steps">
<tr><td>تشغيل التطبيق</td><td>تشغيل الملف <code>run.ps1</code> من مجلد المشروع، ثم فتح <code>http://localhost:5280</code> في المتصفح.</td></tr>
<tr><td>قاعدة البيانات</td><td>SQL Server على الجهاز المحلي <code>localhost</code> — القاعدة <code>SalesInventoryDB</code>.</td></tr>
<tr><td>البيانات الحالية</td><td>{counts.get('Products', 0)} صنفًا، {counts.get('Customers', 0)} عملاء، {counts.get('Suppliers', 0)} موردين، {counts.get('SalesInvoices', 0)} فاتورة بيع، {counts.get('PurchaseInvoices', 0)} فاتورة شراء، {counts.get('StockMovements', 0):,} حركة مخزون.</td></tr>
</table>
<div class="sub">قواعد العمل المطبقة في النظام</div>
<ul><li>ترحيل فاتورة الشراء يزيد رصيد الصنف، وترحيل فاتورة البيع ينقصه بحركة مخزون مرتبطة بالفاتورة.</li>
<li>رفض البيع بكمية أكبر من الرصيد المتاح، مع إلغاء العملية كلها (لا تُحفظ فاتورة ولا حركة).</li>
<li>الإجمالي والخصم والضريبة (14%) تُحسب على الخادم وليس من المتصفح.</li>
<li>لا يُقبل سند قبض أو صرف أكبر من المتبقي على الفاتورة.</li>
<li>كلمات المرور مُخزّنة مشفّرة، وكل عملية مهمة تُسجَّل في سجل العمليات.</li></ul>
<h2 class="red" style="margin-top:14px">ملاحظات هامة جدًا</h2>
<ul class="blue"><li>يتم التسليم والمراجعة مع عضو الهيئة المعاونة المسجّل بالمعمل الخاص بك، وذلك لسرعة تحديد موعد المناقشة.</li>
<li>ضرورة الالتزام بالشكل المطلوب.</li></ul>""")

# ------------------------------------------------------------------ write
html_pages = []
for i, (content, land) in enumerate(pages):
    html_pages.append(f'<section class="page{" land" if land else ""}"><div class="frame"></div>{content}'
                      f'<div class="foot"><span>SALESFLOW ERP · منظومة إدارة المبيعات والمخازن</span><span>إعداد: م. محمد أحمد منسي</span><span>صفحة {i + 1}</span></div></section>')
doc = f'<!DOCTYPE html><html lang="ar" dir="rtl"><head><meta charset="utf-8"><title>تسليم مشروع قواعد البيانات 1 - SALESFLOW ERP</title><style>{CSS}</style></head><body>{"".join(html_pages)}</body></html>'
out = ROOT / "Delivery_Document.html"
out.write_text(doc, encoding="utf-8")
print(f"pages: {len(pages)}  ->  {out}")
