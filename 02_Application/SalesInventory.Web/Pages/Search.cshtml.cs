using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages;

public class SearchModel : AppPageModel
{
    public SearchModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public record Hit(string Kind, string Title, string Sub, string Url);
    public string Q { get; set; } = "";
    public List<Hit> Hits { get; set; } = new();

    public async Task OnGetAsync(string? q)
    {
        Q = (q ?? "").Trim();
        if (Q.Length < 2) return;
        Hits.AddRange(await Db.Products.Where(p => p.ProductName.Contains(Q) || p.ProductCode.Contains(Q) || (p.Barcode != null && p.Barcode.Contains(Q))).Take(10)
            .Select(p => new Hit("product", p.ProductName, p.ProductCode, "/Products/Details/" + p.ProductID)).ToListAsync());
        Hits.AddRange(await Db.Customers.Where(c => c.CustomerName.Contains(Q) || c.CustomerCode.Contains(Q) || (c.Phone != null && c.Phone.Contains(Q))).Take(10)
            .Select(c => new Hit("customer", c.CustomerName, c.CustomerCode, "/Customers/Details/" + c.CustomerID)).ToListAsync());
        Hits.AddRange(await Db.Suppliers.Where(c => c.SupplierName.Contains(Q) || c.SupplierCode.Contains(Q) || (c.Phone != null && c.Phone.Contains(Q))).Take(10)
            .Select(c => new Hit("supplier", c.SupplierName, c.SupplierCode, "/Suppliers/Details/" + c.SupplierID)).ToListAsync());
        Hits.AddRange(await Db.SalesInvoices.Where(i => i.InvoiceNumber.Contains(Q)).Take(10)
            .Select(i => new Hit("sale", i.InvoiceNumber, i.Customer.CustomerName, "/Sales/Details/" + i.SalesInvoiceID)).ToListAsync());
        Hits.AddRange(await Db.PurchaseInvoices.Where(i => i.InvoiceNumber.Contains(Q)).Take(10)
            .Select(i => new Hit("purchase", i.InvoiceNumber, i.Supplier.SupplierName, "/Purchases/Details/" + i.PurchaseInvoiceID)).ToListAsync());
        Hits.AddRange(await Db.SalesReceipts.Where(r => r.ReceiptNumber.Contains(Q)).Take(10)
            .Select(r => new Hit("receipt", r.ReceiptNumber, r.SalesInvoice.InvoiceNumber, "/Receipts/Print/" + r.SalesReceiptID)).ToListAsync());
        Hits.AddRange(await Db.PurchasePayments.Where(r => r.PaymentNumber.Contains(Q)).Take(10)
            .Select(r => new Hit("payment", r.PaymentNumber, r.PurchaseInvoice.InvoiceNumber, "/Payments/Print/" + r.PurchasePaymentID)).ToListAsync());
    }
}
