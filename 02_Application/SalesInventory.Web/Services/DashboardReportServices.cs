using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;

namespace SalesInventory.Web.Services;

public record MonthPoint(string Label, decimal Sales, decimal Purchases, decimal Revenue);
public record CategoryValue(string Category, decimal Value, decimal Quantity);
public record RecentDoc(int Id, string Number, string Party, DateTime Date, decimal Amount, string Status);
public record RecentMove(DateTime Date, string Product, string Warehouse, string Type, decimal In, decimal Out);

public class DashboardData
{
    public DateTime From { get; set; }
    public DateTime To { get; set; }
    public int Products { get; set; }
    public int Customers { get; set; }
    public int Suppliers { get; set; }
    public int Warehouses { get; set; }
    public decimal TotalSales { get; set; }
    public decimal TotalPurchases { get; set; }
    public decimal Receivables { get; set; }
    public decimal Payables { get; set; }
    public decimal InventoryValue { get; set; }
    public int LowStock { get; set; }
    public int SalesCount { get; set; }
    public int PurchaseCount { get; set; }
    public List<MonthPoint> Months { get; set; } = new();
    public List<CategoryValue> Categories { get; set; } = new();
    public List<RecentDoc> RecentSales { get; set; } = new();
    public List<RecentDoc> RecentPurchases { get; set; } = new();
    public List<RecentDoc> RecentReceipts { get; set; } = new();
    public List<RecentMove> RecentMoves { get; set; } = new();
}

public class DashboardService
{
    private readonly SalesInventoryDbContext _db;
    private readonly StockService _stock;

    public DashboardService(SalesInventoryDbContext db, StockService stock) { _db = db; _stock = stock; }

    public async Task<DashboardData> LoadAsync(DateTime from, DateTime to)
    {
        var toEnd = to.Date.AddDays(1);
        var d = new DashboardData { From = from.Date, To = to.Date };

        d.Products = await _db.Products.CountAsync(p => p.IsActive);
        d.Customers = await _db.Customers.CountAsync(c => c.IsActive);
        d.Suppliers = await _db.Suppliers.CountAsync(s => s.IsActive);
        d.Warehouses = await _db.Warehouses.CountAsync(w => w.IsActive);

        var sales = _db.SalesInvoices.Where(i => i.Status == "Posted" && i.InvoiceDate >= from.Date && i.InvoiceDate < toEnd);
        var purchases = _db.PurchaseInvoices.Where(i => i.Status == "Posted" && i.InvoiceDate >= from.Date && i.InvoiceDate < toEnd);
        d.TotalSales = await sales.SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        d.SalesCount = await sales.CountAsync();
        d.TotalPurchases = await purchases.SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        d.PurchaseCount = await purchases.CountAsync();

        var allSales = await _db.SalesInvoices.Where(i => i.Status == "Posted").SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        var allReceipts = await _db.SalesReceipts.SumAsync(r => (decimal?)r.Amount) ?? 0;
        var allPurchases = await _db.PurchaseInvoices.Where(i => i.Status == "Posted").SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        var allPayments = await _db.PurchasePayments.SumAsync(r => (decimal?)r.Amount) ?? 0;
        d.Receivables = allSales - allReceipts + (await _db.Customers.SumAsync(c => (decimal?)c.OpeningBalance) ?? 0);
        d.Payables = allPurchases - allPayments + (await _db.Suppliers.SumAsync(c => (decimal?)c.OpeningBalance) ?? 0);

        d.InventoryValue = await _stock.InventoryValueAsync();
        d.LowStock = await _stock.LowStockCountAsync();

        // Monthly series: up to the last 12 months inside the filter.
        var start = new DateTime(to.Year, to.Month, 1).AddMonths(-11);
        if (start < new DateTime(from.Year, from.Month, 1)) start = new DateTime(from.Year, from.Month, 1);
        var salesByMonth = await _db.SalesInvoices.Where(i => i.Status == "Posted" && i.InvoiceDate >= start && i.InvoiceDate < toEnd)
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(i => i.TotalAmount), Revenue = g.Sum(i => i.SubTotal - i.DiscountAmount) })
            .ToListAsync();
        var purchByMonth = await _db.PurchaseInvoices.Where(i => i.Status == "Posted" && i.InvoiceDate >= start && i.InvoiceDate < toEnd)
            .GroupBy(i => new { i.InvoiceDate.Year, i.InvoiceDate.Month })
            .Select(g => new { g.Key.Year, g.Key.Month, Total = g.Sum(i => i.TotalAmount) })
            .ToListAsync();
        for (var m = start; m <= to; m = m.AddMonths(1))
        {
            var s = salesByMonth.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
            var p = purchByMonth.FirstOrDefault(x => x.Year == m.Year && x.Month == m.Month);
            d.Months.Add(new MonthPoint(m.ToString("MM/yy", CultureInfo.InvariantCulture), s?.Total ?? 0, p?.Total ?? 0, s?.Revenue ?? 0));
        }

        d.Categories = (await _db.StockMovements
                .GroupBy(m => m.Product.Category.CategoryName)
                .Select(g => new
                {
                    Category = g.Key,
                    Value = g.Sum(m => (m.QuantityIn - m.QuantityOut) * m.Product.PurchasePrice),
                    Quantity = g.Sum(m => m.QuantityIn - m.QuantityOut)
                }).ToListAsync())
            .Select(x => new CategoryValue(x.Category, x.Value, x.Quantity))
            .OrderByDescending(x => x.Value).ToList();

        d.RecentSales = await _db.SalesInvoices.OrderByDescending(i => i.SalesInvoiceID).Take(6)
            .Select(i => new RecentDoc(i.SalesInvoiceID, i.InvoiceNumber, i.Customer.CustomerName, i.InvoiceDate, i.TotalAmount, i.Status)).ToListAsync();
        d.RecentPurchases = await _db.PurchaseInvoices.OrderByDescending(i => i.PurchaseInvoiceID).Take(6)
            .Select(i => new RecentDoc(i.PurchaseInvoiceID, i.InvoiceNumber, i.Supplier.SupplierName, i.InvoiceDate, i.TotalAmount, i.Status)).ToListAsync();
        d.RecentReceipts = await _db.SalesReceipts.OrderByDescending(r => r.SalesReceiptID).Take(6)
            .Select(r => new RecentDoc(r.SalesReceiptID, r.ReceiptNumber, r.SalesInvoice.Customer.CustomerName, r.ReceiptDate, r.Amount, r.PaymentMethod)).ToListAsync();
        d.RecentMoves = await _db.StockMovements.OrderByDescending(m => m.StockMovementID).Take(8)
            .Select(m => new RecentMove(m.MovementDate, m.Product.ProductName, m.Warehouse.WarehouseName, m.MovementType, m.QuantityIn, m.QuantityOut)).ToListAsync();
        return d;
    }
}

public enum Align { Start, Num }

public class ReportColumn
{
    public string Title { get; init; } = "";
    public Align Align { get; init; }
}

public class ReportResult
{
    public string Key { get; init; } = "";
    public string Title { get; init; } = "";
    public string? Note { get; set; }
    public List<ReportColumn> Columns { get; } = new();
    public List<string[]> Rows { get; } = new();
    public string[]? Totals { get; set; }

    public string ToCsv()
    {
        var sb = new StringBuilder();
        sb.AppendLine(string.Join(",", Columns.Select(c => Esc(c.Title))));
        foreach (var r in Rows) sb.AppendLine(string.Join(",", r.Select(Esc)));
        if (Totals != null) sb.AppendLine(string.Join(",", Totals.Select(Esc)));
        return sb.ToString();
    }

    private static string Esc(string v)
    {
        v ??= "";
        // Neutralise spreadsheet formula injection.
        if (v.Length > 0 && "=+-@".Contains(v[0]) && !decimal.TryParse(v, NumberStyles.Any, CultureInfo.InvariantCulture, out _)) v = "'" + v;
        return v.Contains(',') || v.Contains('"') || v.Contains('\n') ? "\"" + v.Replace("\"", "\"\"") + "\"" : v;
    }
}

public class ReportService
{
    private readonly SalesInventoryDbContext _db;
    private readonly StockService _stock;
    private readonly Lang L;

    public static readonly string[] Keys =
        { "sales", "purchases", "inventory", "movements", "customers", "suppliers", "performance", "lowstock", "profit" };

    public ReportService(SalesInventoryDbContext db, StockService stock, Lang lang) { _db = db; _stock = stock; L = lang; }

    public string Title(string key) => key switch
    {
        "sales" => L.T("تقرير المبيعات", "Sales Report"),
        "purchases" => L.T("تقرير المشتريات", "Purchase Report"),
        "inventory" => L.T("تقرير المخزون", "Inventory Report"),
        "movements" => L.T("تقرير حركة المخزون", "Stock Movement Report"),
        "customers" => L.T("أرصدة العملاء", "Customer Balances"),
        "suppliers" => L.T("أرصدة الموردين", "Supplier Balances"),
        "performance" => L.T("أداء الأصناف", "Product Performance"),
        "lowstock" => L.T("الأصناف تحت حد الطلب", "Low Stock Report"),
        "profit" => L.T("الربحية التقديرية", "Estimated Profitability"),
        _ => key
    };

    private static ReportColumn C(string t, Align a = Align.Start) => new() { Title = t, Align = a };

    public async Task<ReportResult> BuildAsync(string key, DateTime from, DateTime to)
    {
        var toEnd = to.Date.AddDays(1);
        var r = new ReportResult { Key = key, Title = Title(key) };
        switch (key)
        {
            case "sales":
            {
                r.Columns.AddRange(new[] { C(L.T("رقم الفاتورة", "Invoice")), C(L.T("التاريخ", "Date")), C(L.T("العميل", "Customer")),
                    C(L.T("الحالة", "Status")), C(L.T("الإجمالي", "Total"), Align.Num), C(L.T("المحصّل", "Received"), Align.Num), C(L.T("المتبقي", "Balance"), Align.Num) });
                var rows = await _db.SalesInvoices.Where(i => i.InvoiceDate >= from && i.InvoiceDate < toEnd).OrderBy(i => i.InvoiceDate)
                    .Select(i => new { i.InvoiceNumber, i.InvoiceDate, i.Customer.CustomerName, i.Status, i.TotalAmount, Paid = i.SalesReceipts.Sum(x => (decimal?)x.Amount) ?? 0 }).ToListAsync();
                foreach (var x in rows) r.Rows.Add(new[] { x.InvoiceNumber, L.Date(x.InvoiceDate), x.CustomerName, L.Status(x.Status), L.Money(x.TotalAmount), L.Money(x.Paid), L.Money(x.Status == "Posted" ? x.TotalAmount - x.Paid : 0) });
                var posted = rows.Where(x => x.Status == "Posted").ToList();
                r.Totals = new[] { L.T("الإجمالي (المُرحّل)", "Total (posted)"), "", "", posted.Count.ToString(), L.Money(posted.Sum(x => x.TotalAmount)), L.Money(posted.Sum(x => x.Paid)), L.Money(posted.Sum(x => x.TotalAmount - x.Paid)) };
                break;
            }
            case "purchases":
            {
                r.Columns.AddRange(new[] { C(L.T("رقم الفاتورة", "Invoice")), C(L.T("التاريخ", "Date")), C(L.T("المورد", "Supplier")),
                    C(L.T("الحالة", "Status")), C(L.T("الإجمالي", "Total"), Align.Num), C(L.T("المسدّد", "Paid"), Align.Num), C(L.T("المتبقي", "Balance"), Align.Num) });
                var rows = await _db.PurchaseInvoices.Where(i => i.InvoiceDate >= from && i.InvoiceDate < toEnd).OrderBy(i => i.InvoiceDate)
                    .Select(i => new { i.InvoiceNumber, i.InvoiceDate, i.Supplier.SupplierName, i.Status, i.TotalAmount, Paid = i.PurchasePayments.Sum(x => (decimal?)x.Amount) ?? 0 }).ToListAsync();
                foreach (var x in rows) r.Rows.Add(new[] { x.InvoiceNumber, L.Date(x.InvoiceDate), x.SupplierName, L.Status(x.Status), L.Money(x.TotalAmount), L.Money(x.Paid), L.Money(x.Status == "Posted" ? x.TotalAmount - x.Paid : 0) });
                var posted = rows.Where(x => x.Status == "Posted").ToList();
                r.Totals = new[] { L.T("الإجمالي (المُرحّل)", "Total (posted)"), "", "", posted.Count.ToString(), L.Money(posted.Sum(x => x.TotalAmount)), L.Money(posted.Sum(x => x.Paid)), L.Money(posted.Sum(x => x.TotalAmount - x.Paid)) };
                break;
            }
            case "inventory":
            case "lowstock":
            {
                r.Columns.AddRange(new[] { C(L.T("الكود", "Code")), C(L.T("الصنف", "Product")), C(L.T("التصنيف", "Category")), C(L.T("الوحدة", "Unit")),
                    C(L.T("الرصيد", "Stock"), Align.Num), C(L.T("حد الطلب", "Min."), Align.Num), C(L.T("سعر الشراء", "Cost"), Align.Num), C(L.T("القيمة", "Value"), Align.Num) });
                var totals = await _stock.ProductTotalsAsync();
                var products = await _db.Products.Where(p => p.IsActive).OrderBy(p => p.ProductCode)
                    .Select(p => new { p.ProductID, p.ProductCode, p.ProductName, p.Category.CategoryName, p.Unit.UnitName, p.MinimumStock, p.PurchasePrice }).ToListAsync();
                decimal sumValue = 0; var count = 0;
                foreach (var p in products)
                {
                    var q = totals.TryGetValue(p.ProductID, out var v) ? v : 0;
                    if (key == "lowstock" && q > p.MinimumStock) continue;
                    var value = Money.R(q * p.PurchasePrice); sumValue += value; count++;
                    r.Rows.Add(new[] { p.ProductCode, p.ProductName, p.CategoryName, p.UnitName, L.Qty(q), L.Qty(p.MinimumStock), L.Money(p.PurchasePrice), L.Money(value) });
                }
                r.Totals = new[] { L.T("الإجمالي", "Total"), count.ToString(), "", "", "", "", "", L.Money(sumValue) };
                r.Note = L.T("القيمة محسوبة بسعر الشراء الحالي لكل صنف. الرصيد = إجمالي الوارد − إجمالي المنصرف.", "Value uses each product's current purchase price. Stock = total in − total out.");
                break;
            }
            case "movements":
            {
                r.Columns.AddRange(new[] { C(L.T("التاريخ", "Date")), C(L.T("الصنف", "Product")), C(L.T("المخزن", "Warehouse")), C(L.T("النوع", "Type")),
                    C(L.T("وارد", "In"), Align.Num), C(L.T("منصرف", "Out"), Align.Num), C(L.T("المرجع", "Reference")) });
                var rows = await _db.StockMovements.Where(m => m.MovementDate >= from && m.MovementDate < toEnd).OrderBy(m => m.MovementDate).ThenBy(m => m.StockMovementID)
                    .Select(m => new { m.MovementDate, m.Product.ProductName, m.Warehouse.WarehouseName, m.MovementType, m.QuantityIn, m.QuantityOut, m.Notes }).ToListAsync();
                foreach (var x in rows) r.Rows.Add(new[] { L.Date(x.MovementDate), x.ProductName, x.WarehouseName, L.Movement(x.MovementType), L.Qty(x.QuantityIn), L.Qty(x.QuantityOut), x.Notes ?? "" });
                r.Totals = new[] { L.T("الإجمالي", "Total"), rows.Count.ToString(), "", "", L.Qty(rows.Sum(x => x.QuantityIn)), L.Qty(rows.Sum(x => x.QuantityOut)), "" };
                break;
            }
            case "customers":
            {
                r.Columns.AddRange(new[] { C(L.T("الكود", "Code")), C(L.T("العميل", "Customer")), C(L.T("رصيد افتتاحي", "Opening"), Align.Num),
                    C(L.T("المبيعات المُرحّلة", "Posted sales"), Align.Num), C(L.T("المحصّل", "Received"), Align.Num), C(L.T("الرصيد المستحق", "Balance"), Align.Num) });
                var rows = await _db.Customers.OrderBy(c => c.CustomerCode).Select(c => new
                {
                    c.CustomerCode, c.CustomerName, c.OpeningBalance,
                    Sales = c.SalesInvoices.Where(i => i.Status == "Posted").Sum(i => (decimal?)i.TotalAmount) ?? 0,
                    Paid = c.SalesInvoices.SelectMany(i => i.SalesReceipts).Sum(x => (decimal?)x.Amount) ?? 0
                }).ToListAsync();
                foreach (var x in rows) r.Rows.Add(new[] { x.CustomerCode, x.CustomerName, L.Money(x.OpeningBalance), L.Money(x.Sales), L.Money(x.Paid), L.Money(x.OpeningBalance + x.Sales - x.Paid) });
                r.Totals = new[] { L.T("الإجمالي", "Total"), rows.Count.ToString(), L.Money(rows.Sum(x => x.OpeningBalance)), L.Money(rows.Sum(x => x.Sales)), L.Money(rows.Sum(x => x.Paid)), L.Money(rows.Sum(x => x.OpeningBalance + x.Sales - x.Paid)) };
                break;
            }
            case "suppliers":
            {
                r.Columns.AddRange(new[] { C(L.T("الكود", "Code")), C(L.T("المورد", "Supplier")), C(L.T("رصيد افتتاحي", "Opening"), Align.Num),
                    C(L.T("المشتريات المُرحّلة", "Posted purchases"), Align.Num), C(L.T("المسدّد", "Paid"), Align.Num), C(L.T("الرصيد المستحق", "Balance"), Align.Num) });
                var rows = await _db.Suppliers.OrderBy(c => c.SupplierCode).Select(c => new
                {
                    c.SupplierCode, c.SupplierName, c.OpeningBalance,
                    Purch = c.PurchaseInvoices.Where(i => i.Status == "Posted").Sum(i => (decimal?)i.TotalAmount) ?? 0,
                    Paid = c.PurchaseInvoices.SelectMany(i => i.PurchasePayments).Sum(x => (decimal?)x.Amount) ?? 0
                }).ToListAsync();
                foreach (var x in rows) r.Rows.Add(new[] { x.SupplierCode, x.SupplierName, L.Money(x.OpeningBalance), L.Money(x.Purch), L.Money(x.Paid), L.Money(x.OpeningBalance + x.Purch - x.Paid) });
                r.Totals = new[] { L.T("الإجمالي", "Total"), rows.Count.ToString(), L.Money(rows.Sum(x => x.OpeningBalance)), L.Money(rows.Sum(x => x.Purch)), L.Money(rows.Sum(x => x.Paid)), L.Money(rows.Sum(x => x.OpeningBalance + x.Purch - x.Paid)) };
                break;
            }
            case "performance":
            case "profit":
            {
                var sold = await _db.SalesInvoiceItems.Where(i => i.SalesInvoice.Status == "Posted" && i.SalesInvoice.InvoiceDate >= from && i.SalesInvoice.InvoiceDate < toEnd)
                    .GroupBy(i => i.ProductID).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity), Value = g.Sum(x => x.Quantity * x.UnitPrice - x.DiscountAmount) })
                    .ToDictionaryAsync(x => x.Key);
                var bought = await _db.PurchaseInvoiceItems.Where(i => i.PurchaseInvoice.Status == "Posted" && i.PurchaseInvoice.InvoiceDate >= from && i.PurchaseInvoice.InvoiceDate < toEnd)
                    .GroupBy(i => i.ProductID).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity), Value = g.Sum(x => x.Quantity * x.UnitPrice - x.DiscountAmount) })
                    .ToDictionaryAsync(x => x.Key);
                var products = await _db.Products.OrderBy(p => p.ProductCode).Select(p => new { p.ProductID, p.ProductCode, p.ProductName, p.PurchasePrice }).ToListAsync();

                if (key == "performance")
                {
                    r.Columns.AddRange(new[] { C(L.T("الكود", "Code")), C(L.T("الصنف", "Product")), C(L.T("كمية مباعة", "Qty sold"), Align.Num),
                        C(L.T("قيمة المبيعات", "Sales value"), Align.Num), C(L.T("كمية مشتراة", "Qty bought"), Align.Num), C(L.T("قيمة المشتريات", "Purchase value"), Align.Num) });
                    foreach (var p in products.OrderByDescending(p => sold.TryGetValue(p.ProductID, out var s) ? s.Value : 0))
                    {
                        sold.TryGetValue(p.ProductID, out var s); bought.TryGetValue(p.ProductID, out var b);
                        r.Rows.Add(new[] { p.ProductCode, p.ProductName, L.Qty(s?.Qty ?? 0), L.Money(Money.R(s?.Value ?? 0)), L.Qty(b?.Qty ?? 0), L.Money(Money.R(b?.Value ?? 0)) });
                    }
                    r.Totals = new[] { L.T("الإجمالي", "Total"), "", L.Qty(sold.Values.Sum(x => x.Qty)), L.Money(Money.R(sold.Values.Sum(x => x.Value))), L.Qty(bought.Values.Sum(x => x.Qty)), L.Money(Money.R(bought.Values.Sum(x => x.Value))) };
                    r.Note = L.T("القيم صافية بعد خصم البند وقبل خصم الفاتورة والضريبة. الفواتير المُرحّلة فقط.", "Values are net of line discounts, before invoice discount and tax. Posted invoices only.");
                }
                else
                {
                    // Weighted average purchase cost from all posted purchases up to the end date; product purchase price as fallback.
                    var avgCost = await _db.PurchaseInvoiceItems.Where(i => i.PurchaseInvoice.Status == "Posted" && i.PurchaseInvoice.InvoiceDate < toEnd)
                        .GroupBy(i => i.ProductID).Select(g => new { g.Key, Qty = g.Sum(x => x.Quantity), Value = g.Sum(x => x.Quantity * x.UnitPrice - x.DiscountAmount) })
                        .ToDictionaryAsync(x => x.Key, x => x.Qty > 0 ? x.Value / x.Qty : 0);
                    r.Columns.AddRange(new[] { C(L.T("الكود", "Code")), C(L.T("الصنف", "Product")), C(L.T("كمية مباعة", "Qty sold"), Align.Num),
                        C(L.T("الإيراد", "Revenue"), Align.Num), C(L.T("متوسط التكلفة", "Avg cost"), Align.Num), C(L.T("التكلفة", "Cost"), Align.Num),
                        C(L.T("مجمل الربح", "Gross profit"), Align.Num), C(L.T("الهامش %", "Margin %"), Align.Num) });
                    decimal tRev = 0, tCost = 0;
                    foreach (var p in products)
                    {
                        if (!sold.TryGetValue(p.ProductID, out var s)) continue;
                        var cost = avgCost.TryGetValue(p.ProductID, out var c) && c > 0 ? c : p.PurchasePrice;
                        var rev = Money.R(s.Value); var totalCost = Money.R(s.Qty * cost); var gp = rev - totalCost;
                        tRev += rev; tCost += totalCost;
                        r.Rows.Add(new[] { p.ProductCode, p.ProductName, L.Qty(s.Qty), L.Money(rev), L.Money(Money.R(cost)), L.Money(totalCost), L.Money(gp), rev == 0 ? "0" : (gp / rev * 100).ToString("0.0", CultureInfo.InvariantCulture) });
                    }
                    r.Totals = new[] { L.T("الإجمالي", "Total"), "", "", L.Money(tRev), "", L.Money(tCost), L.Money(tRev - tCost), tRev == 0 ? "0" : ((tRev - tCost) / tRev * 100).ToString("0.0", CultureInfo.InvariantCulture) };
                    r.Note = L.T("تقرير تقديري: التكلفة = متوسط مرجّح لأسعار الشراء المُرحّلة (أو سعر الشراء المسجّل للصنف إن لم توجد مشتريات). الإيراد صافٍ بعد خصم البند وقبل خصم الفاتورة والضريبة.",
                        "Estimate: cost = weighted average of posted purchase prices (or the product's purchase price if none). Revenue is net of line discounts, before invoice discount and tax.");
                }
                break;
            }
            default:
                throw new BusinessException("تقرير غير معروف.");
        }
        return r;
    }
}
