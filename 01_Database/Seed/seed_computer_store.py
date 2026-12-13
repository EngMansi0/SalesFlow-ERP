"""
SALESFLOW ERP - initial business data for a computer & accessories trading company (Arabic).

Everything is entered through the application's own HTTP forms (as the admin user), so invoice
numbers, totals, tax, stock movements and audit entries are produced by the real business rules.
Transactions run chronologically from 2026-01-01 to 2026-12-10, skipping Fridays.

Usage:  python seed_computer_store.py <base_url> <admin_user> <admin_password>
Run it ONLY on an empty database (after 01_Database/Maintenance/DataReset_20261211_DELETES_ALL_DATA.sql).
"""
import html as htmllib, http.cookiejar, re, subprocess, sys, urllib.parse, urllib.request, random
from datetime import date, timedelta
from collections import defaultdict

BASE, USER, PWD = sys.argv[1:4]
rnd = random.Random(2026)
END = date(2026, 12, 10)


def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "localhost", "-d", "SalesInventoryDB", "-E", "-C", "-W", "-h", "-1",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True, encoding="utf-8").stdout
    return [l.strip() for l in out.splitlines() if l.strip()]


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


class Client:
    def __init__(self):
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(http.cookiejar.CookieJar()), NoRedirect)

    def req(self, method, path, data=None):
        body = urllib.parse.urlencode(data, doseq=True).encode() if data is not None else None
        try:
            r = self.op.open(urllib.request.Request(BASE + path, data=body, method=method))
            return r.status, r.headers.get("Location", ""), htmllib.unescape(r.read().decode("utf-8", "replace"))
        except urllib.error.HTTPError as e:
            return e.code, e.headers.get("Location", ""), htmllib.unescape(e.read().decode("utf-8", "replace"))

    def post(self, form_path, data, action=None):
        _, _, page = self.req("GET", form_path)
        tok = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', page).group(1)
        return self.req("POST", action or form_path, dict(data, __RequestVerificationToken=tok))


def must(res, what):
    s, loc, page = res
    if s != 302:
        m = re.search(r'(?:toast-err|text-danger|field-validation-error)[^>]*>(.*?)<', page, re.S)
        sys.exit(f"FAILED: {what} -> HTTP {s} {m.group(1).strip() if m else ''}")
    return loc


def ean13(n12):
    s = sum(int(d) * (3 if i % 2 else 1) for i, d in enumerate(n12))
    return n12 + str((10 - s % 10) % 10)


c = Client()
if must(c.post("/Account/Login", {"UserName": USER, "Password": PWD}), "login") != "/":
    sys.exit("login failed")
if sql("SELECT COUNT(*) FROM Products")[0] != "0" or sql("SELECT COUNT(*) FROM SalesInvoices")[0] != "0":
    sys.exit("Database is not empty - refusing to seed.")

# ------------------------------------------------------------------ master data
UNITS = [("PCS", "قطعة", "قطعة"), ("SET", "طقم", "طقم"), ("BOX", "علبة", "علبة"), ("RLL", "بكرة", "بكرة")]
CATS = [("LAP", "أجهزة لابتوب", "أجهزة اللابتوب للأعمال والدراسة والألعاب"),
        ("DSK", "أجهزة مكتبية", "أجهزة الكمبيوتر المكتبية للشركات والمكاتب"),
        ("MON", "شاشات", "شاشات الكمبيوتر بمختلف المقاسات"),
        ("PRN", "طابعات", "طابعات الليزر والحبر"),
        ("NET", "أجهزة الشبكات", "الراوترات والسويتشات وكابلات الشبكة"),
        ("STO", "وحدات التخزين", "الهاردات الداخلية والخارجية والفلاشات"),
        ("CMP", "مكونات الكمبيوتر", "الرامات وقطع الترقية"),
        ("ACC", "الإكسسوارات", "الماوس والكيبورد والسماعات والكاميرات والحقائب والكابلات"),
        ("PWR", "الطاقة والحماية", "أجهزة UPS والمشتركات الكهربائية")]
WHS = [("WH-01", "المخزن الرئيسي - القاهرة", "القاهرة - مدينة نصر - شارع عباس العقاد"),
       ("WH-02", "مخزن فرع الإسكندرية", "الإسكندرية - سموحة - شارع فوزي معاذ")]
# code, name, category, unit, purchase, sale, minimum
PRODUCTS = [
    ("LAP-001", "لابتوب لينوفو IdeaPad Slim 3 - Core i5 / 8GB / 512GB SSD", "LAP", "PCS", 27500, 31000, 3),
    ("LAP-002", "لابتوب HP 250 G10 - Core i3 / 8GB / 256GB SSD", "LAP", "PCS", 19800, 22500, 3),
    ("LAP-003", "لابتوب ديل Latitude 5440 - Core i7 / 16GB / 512GB SSD", "LAP", "PCS", 41000, 46500, 2),
    ("LAP-004", "لابتوب أسوس TUF Gaming F15 - Core i7 / RTX 4060 / 16GB", "LAP", "PCS", 52000, 58900, 1),
    ("LAP-005", "لابتوب أبل MacBook Air M2 - 8GB / 256GB", "LAP", "PCS", 49500, 55000, 1),
    ("DSK-001", "كمبيوتر مكتبي ديل OptiPlex 7010 - Core i5 / 8GB / 512GB", "DSK", "PCS", 23500, 27000, 2),
    ("DSK-002", "كمبيوتر مكتبي HP ProDesk 400 G9 - Core i5 / 8GB / 256GB", "DSK", "PCS", 21000, 24500, 2),
    ("MON-001", "شاشة سامسونج 24 بوصة FHD IPS", "MON", "PCS", 4900, 5750, 5),
    ("MON-002", "شاشة إل جي 27 بوصة QHD IPS", "MON", "PCS", 8200, 9600, 3),
    ("MON-003", "شاشة ديل 22 بوصة P2222H", "MON", "PCS", 4300, 5100, 4),
    ("PRN-001", "طابعة HP LaserJet M111w ليزر أبيض وأسود", "PRN", "PCS", 5900, 6900, 3),
    ("PRN-002", "طابعة كانون PIXMA G3410 حبر مدمج ألوان", "PRN", "PCS", 6400, 7500, 2),
    ("PRN-003", "طابعة إبسون EcoTank L3250 واي فاي", "PRN", "PCS", 7100, 8200, 2),
    ("NET-001", "راوتر تي بي لينك Archer C6 AC1200", "NET", "PCS", 1650, 2050, 6),
    ("NET-002", "سويتش تي بي لينك 8 منافذ جيجابت TL-SG108", "NET", "PCS", 780, 990, 6),
    ("NET-003", "كابل شبكة Cat6 - بكرة 305 متر", "NET", "RLL", 3200, 3900, 2),
    ("STO-001", "هارد SSD سامسونج 970 EVO Plus 1TB NVMe", "STO", "PCS", 4350, 5100, 5),
    ("STO-002", "هارد SSD كينجستون A400 480GB SATA", "STO", "PCS", 1450, 1800, 8),
    ("STO-003", "هارد خارجي WD Elements 1TB USB 3.0", "STO", "PCS", 2450, 2950, 5),
    ("STO-004", "فلاشة سانديسك Ultra 64GB USB 3.0", "STO", "PCS", 230, 320, 20),
    ("CMP-001", "رامة كينجستون Fury 8GB DDR4 3200", "CMP", "PCS", 1050, 1350, 10),
    ("CMP-002", "رامة كينجستون Fury 16GB DDR4 3200", "CMP", "PCS", 1950, 2450, 6),
    ("ACC-001", "ماوس لوجيتك M185 لاسلكي", "ACC", "PCS", 390, 520, 15),
    ("ACC-002", "كيبورد لوجيتك K120 عربي / إنجليزي", "ACC", "PCS", 300, 420, 15),
    ("ACC-003", "طقم كيبورد وماوس لوجيتك MK270 لاسلكي", "ACC", "SET", 950, 1250, 8),
    ("ACC-004", "سماعة رأس HyperX Cloud Stinger 2", "ACC", "PCS", 2300, 2850, 4),
    ("ACC-005", "كاميرا ويب لوجيتك C270 HD", "ACC", "PCS", 980, 1250, 5),
    ("ACC-006", "حقيبة لابتوب 15.6 بوصة مقاومة للماء", "ACC", "PCS", 380, 550, 10),
    ("ACC-007", "كابل HDMI 4K طول 1.8 متر", "ACC", "PCS", 95, 150, 30),
    ("PWR-001", "جهاز UPS أي بي سي Back-UPS 650VA", "PWR", "PCS", 2950, 3550, 4),
    ("PWR-002", "مشترك كهرباء 6 مخارج بحماية من الجهد الزائد", "PWR", "PCS", 260, 380, 12),
]
CUSTOMERS = [
    ("CUS-001", "عميل نقدي - مبيعات المعرض", "", "القاهرة - المعرض الرئيسي", 0),
    ("CUS-002", "شركة الأفق للمقاولات والتوريدات", "02-24058817", "القاهرة - مصر الجديدة - شارع الحجاز", 0),
    ("CUS-003", "مكتب السلام للمحاسبة والمراجعة", "01224186630", "الجيزة - الدقي - شارع التحرير", 4800),
    ("CUS-004", "مدرسة النخبة الدولية الخاصة", "02-26703315", "القاهرة - التجمع الخامس - الحي الأول", 0),
    ("CUS-005", "مركز الشفاء الطبي", "03-4251908", "الإسكندرية - سيدي جابر - طريق الحرية", 0),
    ("CUS-006", "شركة رؤية للبرمجيات", "01007352291", "القاهرة - المعادي - شارع 9", 0),
    ("CUS-007", "م. خالد عبد الرحمن", "01115624087", "القاهرة - مدينة نصر - الحي السابع", 0),
    ("CUS-008", "أكاديمية المهارات للتدريب", "01279031146", "الجيزة - الشيخ زايد - الحي الثاني", 0),
    ("CUS-009", "مكتبة دار المعرفة", "01092147752", "الإسكندرية - محطة الرمل - شارع صفية زغلول", 0),
    ("CUS-010", "شركة النيل للشحن والخدمات اللوجستية", "03-5468220", "الإسكندرية - المنطقة الحرة - العامرية", 12500),
]
SUPPLIERS = [
    ("SUP-001", "الشركة المتحدة لتوزيع الحاسبات", "02-27534410", "القاهرة - وسط البلد - شارع عبد الخالق ثروت", 0),
    ("SUP-002", "مؤسسة الرواد للإلكترونيات", "02-23916625", "القاهرة - مدينة نصر - شارع الطيران", 0),
    ("SUP-003", "شركة الدلتا لمستلزمات الشبكات", "01004483907", "القاهرة - المهندسين - شارع جامعة الدول العربية", 0),
    ("SUP-004", "الشركة العربية للطابعات والأحبار", "02-25781194", "القاهرة - العباسية - شارع رمسيس", 0),
    ("SUP-005", "مؤسسة التقنية الحديثة للإكسسوارات", "01226710538", "القاهرة - شارع عبد العزيز - العتبة", 8750),
]
SUPPLIER_OF = {"LAP": "SUP-001", "DSK": "SUP-001", "STO": "SUP-001", "CMP": "SUP-001", "MON": "SUP-002",
               "PRN": "SUP-004", "NET": "SUP-003", "ACC": "SUP-005", "PWR": "SUP-005"}

for code, name, sym in UNITS:
    must(c.post("/Units", {"Input.Id": 0, "Input.Code": code, "Input.Name": name, "Input.Symbol": sym, "Input.IsActive": "true"}, "/Units?handler=Save"), f"unit {code}")
for code, name, desc in CATS:
    must(c.post("/Categories", {"Input.Id": 0, "Input.Code": code, "Input.Name": name, "Input.Description": desc, "Input.IsActive": "true"}, "/Categories?handler=Save"), f"category {code}")
for code, name, loc in WHS:
    must(c.post("/Warehouses", {"Input.Id": 0, "Input.Code": code, "Input.Name": name, "Input.Location": loc, "Input.IsActive": "true"}, "/Warehouses?handler=Save"), f"warehouse {code}")


def ids(table, key, code_col):
    return {r.split("|")[1]: int(r.split("|")[0]) for r in sql(f"SELECT CONCAT({key},'|',{code_col}) FROM {table}")}


unit_id, cat_id, wh_id = ids("Units", "UnitID", "UnitCode"), ids("Categories", "CategoryID", "CategoryCode"), ids("Warehouses", "WarehouseID", "WarehouseCode")
for i, (code, name, cat, unit, pp, sp, mn) in enumerate(PRODUCTS):
    must(c.post("/Products/Edit", {"Input.Id": 0, "Input.Code": code, "Input.Name": name, "Input.Barcode": ean13(f"20026{i + 1:07d}"),
                                   "Input.CategoryID": cat_id[cat], "Input.UnitID": unit_id[unit], "Input.PurchasePrice": pp,
                                   "Input.SalePrice": sp, "Input.MinimumStock": mn, "Input.IsActive": "true"}), f"product {code}")
for path, rows in (("/Customers/Edit", CUSTOMERS), ("/Suppliers/Edit", SUPPLIERS)):
    for code, name, phone, addr, ob in rows:
        must(c.post(path, {"Input.Id": 0, "Input.Code": code, "Input.Name": name, "Input.Phone": phone, "Input.Address": addr,
                           "Input.OpeningBalance": ob, "Input.IsActive": "true"}), f"party {code}")
prod_id, cus_id, sup_id = ids("Products", "ProductID", "ProductCode"), ids("Customers", "CustomerID", "CustomerCode"), ids("Suppliers", "SupplierID", "SupplierCode")
P = {p[0]: p for p in PRODUCTS}
print(f"master data: {len(UNITS)} units, {len(CATS)} categories, {len(WHS)} warehouses, {len(PRODUCTS)} products, {len(CUSTOMERS)} customers, {len(SUPPLIERS)} suppliers")

# ------------------------------------------------------------------ plan the year
def workdays(y, m):
    d = date(y, m, 1)
    while d.month == m and d <= END:
        if d.weekday() != 4:  # Friday off
            yield d
        d += timedelta(days=1)


# typical baskets: (customer pool, warehouse, list of (product, qty range))
WALKIN = [[("LAP-001", (1, 1)), ("ACC-006", (1, 1)), ("ACC-001", (1, 1))], [("LAP-002", (1, 1)), ("ACC-001", (1, 1))],
          [("LAP-005", (1, 1))], [("LAP-004", (1, 1)), ("ACC-004", (1, 1))], [("MON-001", (1, 2)), ("ACC-007", (1, 2))],
          [("STO-004", (1, 3)), ("ACC-002", (1, 1))], [("PRN-002", (1, 1))], [("NET-001", (1, 1))], [("STO-003", (1, 1))],
          [("CMP-001", (1, 2)), ("STO-002", (1, 1))], [("ACC-003", (1, 1)), ("ACC-005", (1, 1))], [("PWR-001", (1, 1)), ("PWR-002", (1, 2))]]
B2B = {
    "CUS-002": [[("DSK-001", (3, 6)), ("MON-001", (3, 6)), ("ACC-003", (3, 6)), ("PWR-001", (2, 4))], [("LAP-003", (2, 4)), ("ACC-006", (2, 4))]],
    "CUS-003": [[("LAP-002", (1, 3)), ("PRN-001", (1, 1))], [("STO-003", (1, 2)), ("PWR-002", (2, 4))]],
    "CUS-004": [[("DSK-002", (5, 10)), ("MON-003", (5, 10)), ("ACC-003", (5, 10)), ("PWR-002", (5, 10))], [("NET-002", (2, 4)), ("NET-003", (1, 2)), ("NET-001", (1, 3))]],
    "CUS-006": [[("LAP-003", (2, 5)), ("MON-002", (2, 5)), ("ACC-004", (2, 4))], [("STO-001", (3, 6)), ("CMP-002", (3, 6))]],
    "CUS-007": [[("LAP-004", (1, 1)), ("MON-002", (1, 1)), ("ACC-004", (1, 1))], [("STO-001", (1, 1)), ("CMP-002", (1, 2))]],
    "CUS-008": [[("LAP-001", (3, 8)), ("ACC-006", (3, 8)), ("ACC-005", (2, 4))], [("PRN-003", (1, 2)), ("STO-004", (10, 20))]],
    "CUS-005": [[("DSK-001", (2, 4)), ("MON-001", (2, 4)), ("PRN-001", (1, 2)), ("PWR-001", (1, 3))]],
    "CUS-009": [[("PRN-002", (1, 2)), ("STO-004", (10, 25)), ("ACC-007", (5, 10))], [("PRN-003", (1, 1)), ("ACC-002", (3, 6))]],
    "CUS-010": [[("LAP-002", (3, 6)), ("ACC-003", (3, 6)), ("NET-001", (1, 2))], [("DSK-002", (2, 4)), ("MON-003", (2, 4)), ("PWR-001", (2, 3))]],
}
ALEX = {"CUS-005", "CUS-009", "CUS-010"}  # served from the Alexandria branch
NOTES_B2B = ["توريد وتسليم بمقر العميل", "طلبية حسب عرض السعر المعتمد", "توريد لتجهيز مكاتب جديدة", "تجهيز معمل حاسب", "ترقية أجهزة الموظفين", ""]

sales = []  # (date, customer, wh, lines, invoice discount, note)
for m in range(1, 13):
    days = list(workdays(2026, m))
    if not days:
        continue
    season = 1.35 if m in (8, 9) else (1.2 if m in (1, 12) else 1.0)  # back-to-school and year-end
    for _ in range(round(rnd.randint(9, 12) * season)):  # walk-in shop sales
        basket = rnd.choice(WALKIN)
        sales.append((rnd.choice(days), "CUS-001", rnd.choice(["WH-01"] * 3 + ["WH-02"]), [(p, rnd.randint(*q)) for p, q in basket], 0, ""))
    for cus in rnd.sample(list(B2B), k=rnd.randint(3, 5)):  # company orders
        basket = rnd.choice(B2B[cus])
        lines = [(p, rnd.randint(*q)) for p, q in basket]
        sub = sum(P[p][5] * q for p, q in lines)
        disc = round(sub * rnd.choice([0, 0, 0.02, 0.03, 0.05]) / 50) * 50
        sales.append((rnd.choice(days), cus, "WH-02" if cus in ALEX else "WH-01", lines, disc, rnd.choice(NOTES_B2B)))
sales.sort(key=lambda s: s[0])

# purchases: at the start of each month restock every warehouse for that month's demand plus a safety level
purchases = []  # (date, supplier, wh, lines, note)
stock = defaultdict(float)
inflation = lambda d: 1.0 if d.month < 7 else 1.03  # suppliers raised prices ~3% mid-year
for m in range(1, 13):
    days = list(workdays(2026, m))
    if not days:
        continue
    need = defaultdict(float)
    for d, cus, wh, lines, _, _ in sales:
        if d.month == m:
            for p, q in lines:
                need[(p, wh)] += q
    by_sup = defaultdict(list)
    for (code, *_rest) in PRODUCTS:
        for wh in ("WH-01", "WH-02"):
            target = need[(code, wh)] + P[code][6] * (2 if wh == "WH-01" else 1)
            q = max(0, round(target - stock[(code, wh)]))
            if q:
                by_sup[(SUPPLIER_OF[P[code][2]], wh)].append((code, q))
                stock[(code, wh)] += q
    for d, cus, wh, lines, _, _ in sales:
        if d.month == m:
            for p, q in lines:
                stock[(p, wh)] -= q
    pdate = days[0]
    for (sup, wh), lines in sorted(by_sup.items()):
        purchases.append((pdate, sup, wh, lines, f"فاتورة المورد رقم {rnd.randint(10000, 99999)}"))

# ------------------------------------------------------------------ enter everything in date order
def form(party, d, wh, lines, disc, note):
    f = {"Input.PartyID": party, "Input.WarehouseID": wh_id[wh], "Input.InvoiceDate": d.isoformat(), "Input.DiscountAmount": disc,
         "Input.TaxRate": 14, "Input.Notes": note, "mode": "post"}
    for i, (p, q, price) in enumerate(lines):
        f.update({f"Input.Lines[{i}].ProductID": prod_id[p], f"Input.Lines[{i}].Quantity": q,
                  f"Input.Lines[{i}].UnitPrice": price, f"Input.Lines[{i}].DiscountAmount": 0})
    return f


def total_of(table, key, i):
    return float(sql(f"SELECT TotalAmount FROM {table} WHERE {key}={i}")[0])


events = [(d, 0, x) for x in purchases for d in [x[0]]] + [(d, 1, x) for x in sales for d in [x[0]]]
events.sort(key=lambda e: (e[0], e[1]))
later = []  # receipts/payments due after the invoice date
n_pi = n_si = 0
for d, kind, x in events:
    if kind == 0:
        _, sup, wh, lines, note = x
        loc = must(c.post("/Purchases/Create", form(sup_id[sup], d, wh, [(p, q, round(P[p][4] * inflation(d))) for p, q in lines], 0, note)), f"purchase {d}")
        pid = int(re.search(r"/(\d+)$", loc).group(1)); n_pi += 1
        tot = total_of("PurchaseInvoices", "PurchaseInvoiceID", pid)
        age = (END - d).days
        if age > 45:      # older invoices are fully settled, sometimes in two transfers
            if rnd.random() < 0.4:
                later.append((d + timedelta(days=rnd.randint(5, 12)), "pay", pid, round(tot * 0.5, 2), "BankTransfer", "دفعة أولى"))
                later.append((d + timedelta(days=rnd.randint(25, 40)), "pay", pid, round(tot - round(tot * 0.5, 2), 2), "BankTransfer", "سداد باقي الفاتورة"))
            else:
                later.append((d + timedelta(days=rnd.randint(7, 30)), "pay", pid, tot, "BankTransfer", "سداد الفاتورة بالكامل"))
        elif age > 15:    # recent: half paid
            later.append((d + timedelta(days=rnd.randint(3, 10)), "pay", pid, round(tot * 0.5, 2), "BankTransfer", "دفعة تحت الحساب"))
        # the last two weeks' invoices are still open
    else:
        _, cus, wh, lines, disc, note = x
        loc = must(c.post("/Sales/Create", form(cus_id[cus], d, wh, [(p, q, P[p][5]) for p, q in lines], disc, note)), f"sale {d} {cus}")
        sid = int(re.search(r"/(\d+)$", loc).group(1)); n_si += 1
        tot = total_of("SalesInvoices", "SalesInvoiceID", sid)
        if cus == "CUS-001":  # shop customers pay at the counter
            later.append((d, "rcv", sid, tot, rnd.choice(["Cash", "Cash", "Card"]), "تحصيل نقدي بالمعرض"))
        else:
            age = (END - d).days
            if age > 60:
                if rnd.random() < 0.5:
                    later.append((d + timedelta(days=rnd.randint(0, 7)), "rcv", sid, round(tot * 0.4, 2), "BankTransfer", "دفعة مقدمة"))
                    later.append((d + timedelta(days=rnd.randint(20, 45)), "rcv", sid, round(tot - round(tot * 0.4, 2), 2), "BankTransfer", "سداد باقي الفاتورة"))
                else:
                    later.append((d + timedelta(days=rnd.randint(10, 40)), "rcv", sid, tot, rnd.choice(["BankTransfer", "Other"]), "تحصيل الفاتورة بالكامل"))
            elif age > 10:
                later.append((d + timedelta(days=rnd.randint(0, 7)), "rcv", sid, round(tot * 0.5, 2), "BankTransfer", "دفعة مقدمة 50%"))

n_rc = n_pp = 0
for d, kind, inv, amt, method, note in sorted(later, key=lambda t: t[0]):
    d = min(d, END)
    if amt <= 0:
        continue
    path = "/Receipts/Create" if kind == "rcv" else "/Payments/Create"
    must(c.post(path, {"Input.InvoiceID": inv, "Input.Amount": f"{amt:.2f}", "Input.Method": method, "Input.Date": d.isoformat(), "Input.Notes": note}), f"{kind} {inv}")
    if kind == "rcv":
        n_rc += 1
    else:
        n_pp += 1

print(f"transactions: {n_pi} purchase invoices, {n_si} sales invoices, {n_rc} receipts, {n_pp} supplier payments")
