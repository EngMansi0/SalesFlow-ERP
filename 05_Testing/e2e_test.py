"""
SALESFLOW ERP - end-to-end test through the real HTTP forms and the real SQL Server database.

It signs in, enters clearly-labelled test data (notes contain "TEST"), exercises every business
rule (stock checks, rollback, over-payment, cancellation, permissions) and verifies the database
after each step. It never deletes or updates existing rows directly.

Usage:  python e2e_test.py <base_url> <admin_user> <admin_password> [--seed]
  --seed  also creates the demo transactions spread over several months (run once).
"""
import html as htmllib, http.cookiejar, re, subprocess, sys, urllib.parse, urllib.request, random, string

BASE, USER, PWD = sys.argv[1], sys.argv[2], sys.argv[3]
SEED = "--seed" in sys.argv
RESULTS = []


def sql(q):
    out = subprocess.run(["sqlcmd", "-S", "localhost", "-d", "SalesInventoryDB", "-E", "-C", "-W", "-h", "-1",
                          "-Q", "SET NOCOUNT ON; " + q], capture_output=True, text=True, encoding="utf-8").stdout
    return [l.strip() for l in out.splitlines() if l.strip()]


def scalar(q):
    r = sql(q)
    return r[0] if r else None


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, *a, **k):
        return None


class Client:
    def __init__(self):
        self.jar = http.cookiejar.CookieJar()
        self.op = urllib.request.build_opener(urllib.request.HTTPCookieProcessor(self.jar), NoRedirect)

    def req(self, method, path, data=None):
        body = urllib.parse.urlencode(data, doseq=True).encode() if data is not None else None
        r = urllib.request.Request(BASE + path, data=body, method=method)
        try:
            resp = self.op.open(r)
            return resp.status, resp.headers.get("Location", ""), htmllib.unescape(resp.read().decode("utf-8", "replace"))
        except urllib.error.HTTPError as e:
            return e.code, e.headers.get("Location", ""), htmllib.unescape(e.read().decode("utf-8", "replace"))

    def token(self, path):
        s, _, html = self.req("GET", path)
        m = re.search(r'name="__RequestVerificationToken" type="hidden" value="([^"]+)"', html)
        return s, (m.group(1) if m else None), html

    def post(self, form_path, data, action=None):
        _, tok, _ = self.token(form_path)
        data = dict(data)
        data["__RequestVerificationToken"] = tok
        return self.req("POST", action or form_path, data)

    def login(self, user, pwd):
        s, loc, _ = self.post("/Account/Login", {"UserName": user, "Password": pwd})
        return s == 302 and loc == "/"


def check(name, cond, detail=""):
    RESULTS.append((name, bool(cond), detail))
    print(("PASS " if cond else "FAIL ") + name + (f"  [{detail}]" if detail else ""))


def flash_error(html):
    m = re.search(r'toast-err[^>]*>.*?<span>(.*?)</span>', html, re.S)
    return m.group(1).strip() if m else ""


def stock(pid, wid=1):
    return float(scalar(f"SELECT ISNULL(SUM(QuantityIn-QuantityOut),0) FROM StockMovements WHERE ProductID={pid} AND WarehouseID={wid}"))


def invoice_form(party, date, lines, disc=0, tax=14, notes="TEST", wh=1):
    d = {"Input.PartyID": party, "Input.WarehouseID": wh, "Input.InvoiceDate": date, "Input.DiscountAmount": disc,
         "Input.TaxRate": tax, "Input.Notes": notes}
    for i, (pid, qty, price, ld) in enumerate(lines):
        d[f"Input.Lines[{i}].ProductID"] = pid
        d[f"Input.Lines[{i}].Quantity"] = qty
        d[f"Input.Lines[{i}].UnitPrice"] = price
        d[f"Input.Lines[{i}].DiscountAmount"] = ld
    return d


def new_id(loc):
    m = re.search(r"/(\d+)$", loc)
    return int(m.group(1)) if m else None


c = Client()
check("Login with admin", c.login(USER, PWD))
c2 = Client()
check("Login rejected with wrong password", not c2.login(USER, "wrong-password"))
check("Anonymous user redirected to login", Client().req("GET", "/Sales")[0] == 302)

# ---------------- master data ----------------
tag = "".join(random.choices(string.ascii_uppercase, k=4))
s, loc, _ = c.post("/Categories", {"Input.Id": 0, "Input.Code": f"TST-{tag}", "Input.Name": f"Test Category {tag}", "Input.Description": "TEST data", "Input.IsActive": "true"}, "/Categories?handler=Save")
check("Create category", s == 302 and scalar(f"SELECT COUNT(*) FROM Categories WHERE CategoryCode='TST-{tag}'") == "1")
s, _, html = c.post("/Categories", {"Input.Id": 0, "Input.Code": f"TST-{tag}", "Input.Name": f"Dup {tag}", "Input.IsActive": "true"}, "/Categories?handler=Save")
check("Duplicate category code rejected", s == 200 and "مستخدم" in html)

s, loc, _ = c.post("/Customers/Edit", {"Input.Id": 0, "Input.Code": f"CUS-T{tag}", "Input.Name": f"عميل تجريبي {tag}", "Input.Phone": "01000000000", "Input.Email": "test@example.com", "Input.OpeningBalance": "0", "Input.IsActive": "true"})
cust_new = new_id(loc)
check("Create customer", s == 302 and cust_new)
s, _, html = c.post("/Customers/Edit", {"Input.Id": 0, "Input.Code": f"CUS-X{tag}", "Input.Name": "x", "Input.Email": "not-an-email", "Input.OpeningBalance": "-5"})
check("Invalid customer (bad email, negative balance) rejected", s == 200 and scalar(f"SELECT COUNT(*) FROM Customers WHERE CustomerCode='CUS-X{tag}'") == "0")

s, loc, _ = c.post("/Suppliers/Edit", {"Input.Id": 0, "Input.Code": f"SUP-T{tag}", "Input.Name": f"مورد تجريبي {tag}", "Input.Phone": "0220000000", "Input.OpeningBalance": "0", "Input.IsActive": "true"})
check("Create supplier", s == 302 and new_id(loc))

cat_id = scalar(f"SELECT CategoryID FROM Categories WHERE CategoryCode='TST-{tag}'")
s, loc, _ = c.post("/Products/Edit", {"Input.Id": 0, "Input.Code": f"PRD-T{tag}", "Input.Name": f"Test Product {tag}", "Input.CategoryID": cat_id, "Input.UnitID": 1, "Input.PurchasePrice": "100", "Input.SalePrice": "150", "Input.MinimumStock": "2", "Input.IsActive": "true"})
prod_new = new_id(loc)
check("Create product", s == 302 and prod_new)
s, _, html = c.post("/Products/Edit", {"Input.Id": 0, "Input.Code": f"PRD-N{tag}", "Input.Name": "neg", "Input.CategoryID": cat_id, "Input.UnitID": 1, "Input.PurchasePrice": "-1", "Input.SalePrice": "5", "Input.MinimumStock": "0"})
check("Negative price rejected", s == 200 and scalar(f"SELECT COUNT(*) FROM Products WHERE ProductCode='PRD-N{tag}'") == "0")

# ---------------- stock adjustment ----------------
s, _, _ = c.post("/Inventory/Adjust", {"Input.ProductID": prod_new, "Input.WarehouseID": 1, "Input.Type": "Opening", "Input.Quantity": "10", "Input.Notes": "TEST opening balance"})
check("Opening balance movement", s == 302 and stock(prod_new) == 10, f"stock={stock(prod_new)}")
s, _, html = c.post("/Inventory/Adjust", {"Input.ProductID": prod_new, "Input.WarehouseID": 1, "Input.Type": "AdjustmentOut", "Input.Quantity": "999", "Input.Notes": "TEST too much"})
check("Adjustment out beyond stock rejected", s == 200 and stock(prod_new) == 10)

# ---------------- purchase ----------------
before = stock(prod_new)
s, loc, _ = c.post("/Purchases/Create", dict(invoice_form(1, "2026-12-01", [(prod_new, 5, 100, 0)], tax=14, notes="TEST purchase"), mode="post"))
pi = new_id(loc)
row = sql(f"SELECT CONCAT(SubTotal,'|',TaxAmount,'|',TotalAmount,'|',Status) FROM PurchaseInvoices WHERE PurchaseInvoiceID={pi}")
check("Purchase invoice posted", s == 302 and pi and row and row[0].endswith("Posted"), row[0] if row else "")
check("Purchase totals computed on server (500 + 14% = 570)", row and row[0].startswith("500.00|70.00|570.00"), row[0] if row else "")
check("Purchase increased stock by 5", stock(prod_new) == before + 5, f"{before} -> {stock(prod_new)}")
check("One stock movement per product for the purchase", scalar(f"SELECT COUNT(*) FROM StockMovements WHERE ReferenceType='PurchaseInvoice' AND ReferenceID={pi}") == "1")

# ---------------- sales ----------------
before = stock(prod_new)
lines = [(prod_new, 3, 150, 10)]
s, loc, _ = c.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-05", lines, disc=20, tax=14, notes="TEST sale"), mode="post"))
si = new_id(loc)
row = sql(f"SELECT CONCAT(SubTotal,'|',DiscountAmount,'|',TaxAmount,'|',TotalAmount,'|',Status) FROM SalesInvoices WHERE SalesInvoiceID={si}")
# 3*150-10 = 440 ; -20 = 420 ; tax 14% = 58.80 ; total 478.80
check("Sales invoice posted with correct totals (440-20+58.80=478.80)", row and row[0] == "440.00|20.00|58.80|478.80|Posted", row[0] if row else "")
check("Sale reduced stock by 3", stock(prod_new) == before - 3, f"{before} -> {stock(prod_new)}")

# Tampered client total cannot matter: server ignores anything but lines. Over-stock must fail and roll back.
inv_count = scalar("SELECT COUNT(*) FROM SalesInvoices")
mv_count = scalar("SELECT COUNT(*) FROM StockMovements")
s, _, html = c.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-06", [(prod_new, 9999, 150, 0)], notes="TEST overstock"), mode="post"))
check("Sale beyond available stock refused", s == 200 and "الرصيد غير كافٍ" in html, flash_error(html)[:80])
check("Rollback: no invoice and no movement left behind", scalar("SELECT COUNT(*) FROM SalesInvoices") == inv_count and scalar("SELECT COUNT(*) FROM StockMovements") == mv_count)

s, _, html = c.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-06", [(prod_new, 1, 150, 500)], notes="TEST bad discount"), mode="post"))
check("Line discount larger than line value refused", s == 200 and scalar("SELECT COUNT(*) FROM SalesInvoices") == inv_count)
s, _, html = c.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-06", [(prod_new, -2, 150, 0)], notes="TEST negative qty"), mode="post"))
check("Negative quantity refused", s == 200 and scalar("SELECT COUNT(*) FROM SalesInvoices") == inv_count)

# Draft does not touch stock, posting later does.
before = stock(prod_new)
s, loc, _ = c.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-07", [(prod_new, 2, 150, 0)], tax=0, notes="TEST draft"), mode="draft"))
draft = new_id(loc)
check("Draft saved without touching stock", s == 302 and stock(prod_new) == before and scalar(f"SELECT Status FROM SalesInvoices WHERE SalesInvoiceID={draft}") == "Draft")
s, _, _ = c.post(f"/Sales/Details/{draft}", {}, f"/Sales/Details/{draft}?handler=Post")
check("Posting a draft reduces stock", stock(prod_new) == before - 2)
s, _, _ = c.post(f"/Sales/Details/{draft}", {}, f"/Sales/Details/{draft}?handler=Post")
check("Posting twice does not duplicate movements", scalar(f"SELECT COUNT(*) FROM StockMovements WHERE ReferenceType='SalesInvoice' AND ReferenceID={draft}") == "1")

# ---------------- receipts ----------------
s, loc, _ = c.post("/Receipts/Create", {"Input.InvoiceID": si, "Input.Amount": "200", "Input.Method": "Cash", "Input.Date": "2026-12-08", "Input.Notes": "TEST partial"})
check("Partial receipt recorded", s == 302 and scalar(f"SELECT SUM(Amount) FROM SalesReceipts WHERE SalesInvoiceID={si}") == "200.00")
s, _, html = c.post("/Receipts/Create", {"Input.InvoiceID": si, "Input.Amount": "1000", "Input.Method": "Cash", "Input.Date": "2026-12-08"})
check("Over-payment refused", s == 200 and "أكبر من المتبقي" in html and scalar(f"SELECT SUM(Amount) FROM SalesReceipts WHERE SalesInvoiceID={si}") == "200.00")
s, _, _ = c.post("/Receipts/Create", {"Input.InvoiceID": si, "Input.Amount": "278.80", "Input.Method": "Card", "Input.Date": "2026-12-09", "Input.Notes": "TEST settle"})
check("Invoice fully settled", scalar(f"SELECT SUM(Amount) FROM SalesReceipts WHERE SalesInvoiceID={si}") == "478.80")
s, _, html = c.post(f"/Sales/Details/{si}", {}, f"/Sales/Details/{si}?handler=Cancel")
check("Cannot cancel an invoice that has receipts", scalar(f"SELECT Status FROM SalesInvoices WHERE SalesInvoiceID={si}") == "Posted")

# ---------------- payments ----------------
s, _, _ = c.post("/Payments/Create", {"Input.InvoiceID": pi, "Input.Amount": "570", "Input.Method": "BankTransfer", "Input.Date": "2026-12-09", "Input.Notes": "TEST supplier payment"})
check("Supplier payment recorded", scalar(f"SELECT SUM(Amount) FROM PurchasePayments WHERE PurchaseInvoiceID={pi}") == "570.00")

# ---------------- cancellation reverses stock ----------------
before = stock(prod_new)
s, _, _ = c.post(f"/Sales/Details/{draft}", {}, f"/Sales/Details/{draft}?handler=Cancel")
check("Cancelling posted sale returns stock", scalar(f"SELECT Status FROM SalesInvoices WHERE SalesInvoiceID={draft}") == "Cancelled" and stock(prod_new) == before + 2)

# ---------------- users & permissions ----------------
uname = f"sales{tag.lower()}"
s, _, _ = c.post("/Users", {"Input.Id": 0, "Input.UserName": uname, "Input.FullName": "Test Sales Employee", "Input.Role": "SalesEmployee", "Input.Password": "TestPass#2026", "Input.IsActive": "true"}, "/Users?handler=Save")
check("Create SalesEmployee user (password stored hashed)", s == 302 and scalar(f"SELECT CASE WHEN PasswordHash LIKE 'AQAAAA%' THEN 1 ELSE 0 END FROM AppUsers WHERE UserName='{uname}'") == "1")
e = Client()
check("Sales employee can sign in", e.login(uname, "TestPass#2026"))
check("Sales employee blocked from Users admin", e.req("GET", "/Users")[0] in (302, 403))
check("Sales employee blocked from purchase creation", e.req("GET", "/Purchases/Create")[0] in (302, 403))
s, _, _ = e.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-09", [(prod_new, 1, 150, 0)], notes=f"TEST emp post {tag}"), mode="post"))
check("Sales employee cannot post invoices (Forbid)", s in (302, 403) and scalar(f"SELECT COUNT(*) FROM SalesInvoices WHERE Notes='TEST emp post {tag}'") == "0")
s, loc, _ = e.post("/Sales/Create", dict(invoice_form(cust_new, "2026-12-09", [(prod_new, 1, 150, 0)], notes=f"TEST emp draft {tag}"), mode="draft"))
check("Sales employee can save a draft", s == 302 and scalar(f"SELECT COUNT(*) FROM SalesInvoices WHERE Notes='TEST emp draft {tag}'") == "1")
check("CSRF: POST without token rejected", c.req("POST", "/Customers/Edit", {"Input.Code": "X", "Input.Name": "X"})[0] == 400)

check("Audit log records the operations", int(scalar("SELECT COUNT(*) FROM AuditLogs WHERE Action IN ('Post','Receipt','Payment','Create')")) >= 8)
check("Data integrity: no negative stock anywhere", scalar("SELECT COUNT(*) FROM (SELECT ProductID,WarehouseID FROM StockMovements GROUP BY ProductID,WarehouseID HAVING SUM(QuantityIn-QuantityOut)<0) x") == "0")
check("Data integrity: stored totals match items", scalar("""SELECT COUNT(*) FROM SalesInvoices i WHERE i.SubTotal <> (SELECT SUM(LineTotal) FROM SalesInvoiceItems x WHERE x.SalesInvoiceID=i.SalesInvoiceID)
   OR i.TotalAmount <> i.SubTotal - i.DiscountAmount + i.TaxAmount""") == "0")

# ---------------- cleanup: keep test records out of the live figures (no deletes) ----------------
# Test products get their stock adjusted out through the normal movement flow, then test
# master records are deactivated. Everything stays in the database for the audit trail.
for pid in sql("SELECT ProductID FROM Products WHERE ProductCode LIKE 'PRD-T%'"):
    q = stock(int(pid))
    if q > 0:
        c.post("/Inventory/Adjust", {"Input.ProductID": pid, "Input.WarehouseID": 1, "Input.Type": "AdjustmentOut", "Input.Quantity": f"{q:g}", "Input.Notes": "TEST cleanup - تصفية بيانات الاختبار"})
    if scalar(f"SELECT IsActive FROM Products WHERE ProductID={pid}") == "1":
        c.post("/Products", {}, f"/Products?handler=Toggle&id={pid}")
for did in sql("SELECT SalesInvoiceID FROM SalesInvoices WHERE Status='Draft' AND Notes LIKE 'TEST emp draft%'"):
    c.post(f"/Sales/Details/{did}", {}, f"/Sales/Details/{did}?handler=Cancel")
for cid in sql("SELECT CategoryID FROM Categories WHERE CategoryCode LIKE 'TST-%' AND IsActive=1"):
    c.post("/Categories", {}, f"/Categories?handler=Toggle&id={cid}")
for cid in sql("SELECT CustomerID FROM Customers WHERE CustomerCode LIKE 'CUS-T%' AND IsActive=1"):
    c.post("/Customers", {}, f"/Customers?handler=Toggle&id={cid}")
for sid in sql("SELECT SupplierID FROM Suppliers WHERE SupplierCode LIKE 'SUP-T%' AND IsActive=1"):
    c.post("/Suppliers", {}, f"/Suppliers?handler=Toggle&id={sid}")
for uid in sql("SELECT UserName FROM AppUsers WHERE UserName LIKE 'sales[a-z][a-z][a-z][a-z]' AND IsActive=1"):
    pass  # test users stay active so the permission checks can be repeated by hand
check("Cleanup: test products hold no stock", scalar("SELECT ISNULL(SUM(m.QuantityIn-m.QuantityOut),0) FROM StockMovements m JOIN Products p ON p.ProductID=m.ProductID WHERE p.ProductCode LIKE 'PRD-T%'") is not None and float(scalar("SELECT ISNULL(SUM(m.QuantityIn-m.QuantityOut),0) FROM StockMovements m JOIN Products p ON p.ProductID=m.ProductID WHERE p.ProductCode LIKE 'PRD-T%'")) == 0)
check("Cleanup: test master records deactivated", scalar("SELECT COUNT(*) FROM Products WHERE ProductCode LIKE 'PRD-T%' AND IsActive=1") == "0")

# ---------------- demo transactions for the dashboard ----------------
if SEED:
    print("\n-- seeding demo transactions --")
    plan_p = [  # (supplier, date, lines[(product, qty, price)])
        (1, "2026-07-04", [(1, 4, 15000), (4, 6, 3600)]),
        (3, "2026-08-02", [(6, 8, 850), (7, 40, 220)]),
        (2, "2026-09-03", [(5, 3, 5200), (3, 15, 300)]),
        (1, "2026-10-05", [(2, 30, 180), (8, 10, 450), (1, 3, 15000)]),
        (3, "2026-11-02", [(6, 6, 850), (4, 4, 3600)]),
        (2, "2026-12-02", [(7, 30, 220), (3, 10, 300)]),
    ]
    plan_s = [  # (customer, date, lines[(product, qty, price, linedisc)], invoice discount, pay fraction)
        (2, "2026-07-15", [(1, 2, 17500, 0), (2, 5, 250, 0)], 500, 1.0),
        (3, "2026-07-28", [(4, 3, 4200, 0)], 0, 1.0),
        (1, "2026-08-12", [(7, 15, 320, 0), (6, 3, 1100, 0)], 0, 1.0),
        (2, "2026-08-25", [(1, 1, 17500, 250)], 0, 0.5),
        (3, "2026-09-10", [(5, 2, 6100, 0), (3, 8, 420, 0)], 200, 1.0),
        (1, "2026-09-22", [(8, 6, 650, 0), (2, 10, 250, 0)], 0, 1.0),
        (2, "2026-10-08", [(1, 3, 17500, 0), (4, 2, 4200, 0)], 1000, 0.6),
        (3, "2026-10-20", [(6, 5, 1100, 0), (7, 12, 320, 0)], 0, 1.0),
        (1, "2026-11-06", [(3, 6, 420, 0), (8, 4, 650, 0), (2, 8, 250, 0)], 0, 1.0),
        (2, "2026-11-18", [(1, 2, 17500, 0)], 0, 0.0),
        (3, "2026-12-03", [(4, 3, 4200, 0), (7, 10, 320, 0)], 300, 0.5),
        (1, "2026-12-08", [(2, 6, 250, 0), (6, 2, 1100, 0)], 0, 1.0),
    ]
    events = [("p", x) for x in plan_p] + [("s", x) for x in plan_s]
    events.sort(key=lambda e: e[1][1])
    for kind, ev in events:
        if kind == "p":
            sup, date, ls = ev
            s, loc, html = c.post("/Purchases/Create", dict(invoice_form(sup, date, [(p, q, pr, 0) for p, q, pr in ls], tax=14, notes="بيانات تجريبية - TEST DEMO"), mode="post"))
            pid_ = new_id(loc)
            check(f"Demo purchase {date}", s == 302 and pid_, flash_error(html))
            if pid_:
                total = float(scalar(f"SELECT TotalAmount FROM PurchaseInvoices WHERE PurchaseInvoiceID={pid_}"))
                pay = round(total * (1.0 if date < "2026-11-01" else 0.5), 2)
                c.post("/Payments/Create", {"Input.InvoiceID": pid_, "Input.Amount": f"{pay:.2f}", "Input.Method": "BankTransfer", "Input.Date": date, "Input.Notes": "TEST DEMO"})
        else:
            cus, date, ls, disc, frac = ev
            s, loc, html = c.post("/Sales/Create", dict(invoice_form(cus, date, ls, disc=disc, tax=14, notes="بيانات تجريبية - TEST DEMO"), mode="post"))
            sid_ = new_id(loc)
            check(f"Demo sale {date}", s == 302 and sid_, flash_error(html))
            if sid_ and frac > 0:
                total = float(scalar(f"SELECT TotalAmount FROM SalesInvoices WHERE SalesInvoiceID={sid_}"))
                c.post("/Receipts/Create", {"Input.InvoiceID": sid_, "Input.Amount": f"{round(total * frac, 2):.2f}", "Input.Method": random.choice(["Cash", "Card", "BankTransfer"]), "Input.Date": date, "Input.Notes": "TEST DEMO"})
    demo_pw = "Demo#" + "".join(random.choice(string.ascii_letters + string.digits) for _ in range(10))  # random, printed once
    print(f"demo role users password: {demo_pw}")
    for role, name in [("SalesManager", "مدير المبيعات"), ("InventoryManager", "أمين المخازن"), ("Accountant", "المحاسب"), ("PurchasingManager", "مدير المشتريات"), ("Viewer", "مشاهد")]:
        c.post("/Users", {"Input.Id": 0, "Input.UserName": role.lower(), "Input.FullName": name, "Input.Role": role, "Input.Password": demo_pw, "Input.IsActive": "true"}, "/Users?handler=Save")

passed = sum(1 for r in RESULTS if r[1])
print(f"\nRESULT: {passed}/{len(RESULTS)} passed")
sys.exit(0 if passed == len(RESULTS) else 1)
