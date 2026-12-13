using System.Data;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Models.Database;

namespace SalesInventory.Web.Services;

public class InvoiceLineInput
{
    public int ProductID { get; set; }
    public decimal Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal DiscountAmount { get; set; }
}

public class InvoiceInput
{
    public int PartyID { get; set; }          // CustomerID or SupplierID
    public int WarehouseID { get; set; }
    public DateTime InvoiceDate { get; set; } = DateTime.Today;
    public decimal DiscountAmount { get; set; }
    public decimal TaxRate { get; set; }       // percent, 0..100
    public string? Notes { get; set; }
    public List<InvoiceLineInput> Lines { get; set; } = new();
}

public record InvoiceTotals(decimal SubTotal, decimal Discount, decimal Tax, decimal Total, List<decimal> LineTotals);

/// <summary>Server-side invoice math. Client totals are only a preview and are never trusted.</summary>
public static class InvoiceCalculator
{
    public static InvoiceTotals Calculate(IReadOnlyList<InvoiceLineInput> lines, decimal invoiceDiscount, decimal taxRate)
    {
        if (lines.Count == 0) throw new BusinessException("أضف صنفًا واحدًا على الأقل للفاتورة.");
        if (taxRate < 0 || taxRate > 100) throw new BusinessException("نسبة الضريبة يجب أن تكون بين 0 و 100.");
        if (invoiceDiscount < 0) throw new BusinessException("خصم الفاتورة لا يمكن أن يكون سالبًا.");

        var lineTotals = new List<decimal>();
        foreach (var l in lines)
        {
            if (l.ProductID <= 0) throw new BusinessException("يوجد بند بدون صنف.");
            if (l.Quantity <= 0) throw new BusinessException("الكمية يجب أن تكون أكبر من صفر.");
            if (l.Quantity != Math.Round(l.Quantity, 3)) throw new BusinessException("الكمية تقبل 3 أرقام عشرية كحد أقصى.");
            if (l.UnitPrice < 0) throw new BusinessException("سعر الوحدة لا يمكن أن يكون سالبًا.");
            if (l.UnitPrice != Math.Round(l.UnitPrice, 2)) throw new BusinessException("السعر يقبل رقمين عشريين كحد أقصى.");
            if (l.DiscountAmount < 0 || l.DiscountAmount > l.Quantity * l.UnitPrice)
                throw new BusinessException("خصم البند يجب أن يكون بين صفر وقيمة البند.");
            lineTotals.Add(Money.R(l.Quantity * l.UnitPrice - l.DiscountAmount));
        }

        var subTotal = lineTotals.Sum();
        var discount = Money.R(invoiceDiscount);
        if (discount > subTotal) throw new BusinessException("خصم الفاتورة أكبر من إجمالي البنود.");
        var tax = Money.R((subTotal - discount) * taxRate / 100m);
        return new InvoiceTotals(subTotal, discount, tax, subTotal - discount + tax, lineTotals);
    }
}

public class SalesService
{
    private readonly SalesInventoryDbContext _db;
    private readonly NumberingService _numbers;
    private readonly StockService _stock;
    private readonly AuditService _audit;

    public SalesService(SalesInventoryDbContext db, NumberingService numbers, StockService stock, AuditService audit)
    {
        _db = db; _numbers = numbers; _stock = stock; _audit = audit;
    }

    public async Task<int> CreateAsync(InvoiceInput input, bool post)
    {
        var totals = InvoiceCalculator.Calculate(input.Lines, input.DiscountAmount, input.TaxRate);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var customer = await _db.Customers.FindAsync(input.PartyID);
        if (customer is not { IsActive: true }) throw new BusinessException("اختر عميلًا نشطًا.");
        var warehouse = await _db.Warehouses.FindAsync(input.WarehouseID);
        if (warehouse is not { IsActive: true }) throw new BusinessException("اختر مخزنًا نشطًا.");
        await EnsureProductsActiveAsync(_db, input.Lines);

        var invoice = new SalesInvoices
        {
            InvoiceNumber = await _numbers.NextAsync("SI", input.InvoiceDate),
            CustomerID = input.PartyID,
            WarehouseID = input.WarehouseID,
            InvoiceDate = input.InvoiceDate,
            SubTotal = totals.SubTotal,
            DiscountAmount = totals.Discount,
            TaxAmount = totals.Tax,
            TotalAmount = totals.Total,
            Status = "Draft",
            Notes = input.Notes,
            CreatedAt = DateTime.Now
        };
        foreach (var l in input.Lines)
        {
            invoice.SalesInvoiceItems.Add(new SalesInvoiceItems
            {
                ProductID = l.ProductID, Quantity = l.Quantity, UnitPrice = l.UnitPrice, DiscountAmount = l.DiscountAmount
            });
        }
        _db.SalesInvoices.Add(invoice);
        await _db.SaveChangesAsync();
        _audit.Add("Create", "SalesInvoices", invoice.InvoiceNumber, $"Total {invoice.TotalAmount}");

        if (post) await PostInternalAsync(invoice);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return invoice.SalesInvoiceID;
    }

    public async Task PostAsync(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.SalesInvoices.Include(i => i.SalesInvoiceItems).FirstOrDefaultAsync(i => i.SalesInvoiceID == id)
                      ?? throw new BusinessException("الفاتورة غير موجودة.");
        await PostInternalAsync(invoice);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private async Task PostInternalAsync(SalesInvoices invoice)
    {
        if (invoice.Status != "Draft") throw new BusinessException("يمكن ترحيل الفواتير في حالة مسودة فقط.");

        var needed = invoice.SalesInvoiceItems.GroupBy(i => i.ProductID).Select(g => new { ProductID = g.Key, Qty = g.Sum(i => i.Quantity) }).ToList();
        foreach (var n in needed)
        {
            var balance = await _stock.BalanceAsync(n.ProductID, invoice.WarehouseID);
            if (balance < n.Qty)
            {
                var name = await _db.Products.Where(p => p.ProductID == n.ProductID).Select(p => p.ProductName).FirstAsync();
                throw new BusinessException($"الرصيد غير كافٍ للصنف «{name}»: المتاح {balance:0.###} والمطلوب {n.Qty:0.###}.");
            }
        }
        foreach (var n in needed)
        {
            _db.StockMovements.Add(new StockMovements
            {
                ProductID = n.ProductID, WarehouseID = invoice.WarehouseID, MovementDate = invoice.InvoiceDate,
                MovementType = "Sale", QuantityIn = 0, QuantityOut = n.Qty,
                ReferenceType = "SalesInvoice", ReferenceID = invoice.SalesInvoiceID,
                Notes = invoice.InvoiceNumber, CreatedAt = DateTime.Now
            });
        }
        invoice.Status = "Posted";
        _audit.Add("Post", "SalesInvoices", invoice.InvoiceNumber, $"Total {invoice.TotalAmount}");
    }

    public async Task CancelAsync(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.SalesInvoices.Include(i => i.SalesInvoiceItems).FirstOrDefaultAsync(i => i.SalesInvoiceID == id)
                      ?? throw new BusinessException("الفاتورة غير موجودة.");
        if (invoice.Status == "Cancelled") throw new BusinessException("الفاتورة ملغاة بالفعل.");
        if (await _db.SalesReceipts.AnyAsync(r => r.SalesInvoiceID == id))
            throw new BusinessException("لا يمكن إلغاء فاتورة عليها مقبوضات.");

        if (invoice.Status == "Posted")
        {
            foreach (var g in invoice.SalesInvoiceItems.GroupBy(i => i.ProductID))
            {
                _db.StockMovements.Add(new StockMovements
                {
                    ProductID = g.Key, WarehouseID = invoice.WarehouseID, MovementDate = DateTime.Now,
                    MovementType = "SalesReturn", QuantityIn = g.Sum(i => i.Quantity), QuantityOut = 0,
                    ReferenceType = "SalesInvoiceCancel", ReferenceID = invoice.SalesInvoiceID,
                    Notes = "إلغاء " + invoice.InvoiceNumber, CreatedAt = DateTime.Now
                });
            }
        }
        invoice.Status = "Cancelled";
        _audit.Add("Cancel", "SalesInvoices", invoice.InvoiceNumber);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    internal static async Task EnsureProductsActiveAsync(SalesInventoryDbContext db, List<InvoiceLineInput> lines)
    {
        var ids = lines.Select(l => l.ProductID).Distinct().ToList();
        var active = await db.Products.Where(p => ids.Contains(p.ProductID) && p.IsActive).Select(p => p.ProductID).ToListAsync();
        if (active.Count != ids.Count) throw new BusinessException("يوجد صنف غير موجود أو غير نشط في البنود.");
    }
}

public class PurchaseService
{
    private readonly SalesInventoryDbContext _db;
    private readonly NumberingService _numbers;
    private readonly StockService _stock;
    private readonly AuditService _audit;

    public PurchaseService(SalesInventoryDbContext db, NumberingService numbers, StockService stock, AuditService audit)
    {
        _db = db; _numbers = numbers; _stock = stock; _audit = audit;
    }

    public async Task<int> CreateAsync(InvoiceInput input, bool post)
    {
        var totals = InvoiceCalculator.Calculate(input.Lines, input.DiscountAmount, input.TaxRate);

        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var supplier = await _db.Suppliers.FindAsync(input.PartyID);
        if (supplier is not { IsActive: true }) throw new BusinessException("اختر موردًا نشطًا.");
        var warehouse = await _db.Warehouses.FindAsync(input.WarehouseID);
        if (warehouse is not { IsActive: true }) throw new BusinessException("اختر مخزنًا نشطًا.");
        await SalesService.EnsureProductsActiveAsync(_db, input.Lines);

        var invoice = new PurchaseInvoices
        {
            InvoiceNumber = await _numbers.NextAsync("PI", input.InvoiceDate),
            SupplierID = input.PartyID,
            WarehouseID = input.WarehouseID,
            InvoiceDate = input.InvoiceDate,
            SubTotal = totals.SubTotal,
            DiscountAmount = totals.Discount,
            TaxAmount = totals.Tax,
            TotalAmount = totals.Total,
            Status = "Draft",
            Notes = input.Notes,
            CreatedAt = DateTime.Now
        };
        foreach (var l in input.Lines)
        {
            invoice.PurchaseInvoiceItems.Add(new PurchaseInvoiceItems
            {
                ProductID = l.ProductID, Quantity = l.Quantity, UnitPrice = l.UnitPrice, DiscountAmount = l.DiscountAmount
            });
        }
        _db.PurchaseInvoices.Add(invoice);
        await _db.SaveChangesAsync();
        _audit.Add("Create", "PurchaseInvoices", invoice.InvoiceNumber, $"Total {invoice.TotalAmount}");

        if (post) PostInternal(invoice);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return invoice.PurchaseInvoiceID;
    }

    public async Task PostAsync(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.PurchaseInvoices.Include(i => i.PurchaseInvoiceItems).FirstOrDefaultAsync(i => i.PurchaseInvoiceID == id)
                      ?? throw new BusinessException("الفاتورة غير موجودة.");
        PostInternal(invoice);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }

    private void PostInternal(PurchaseInvoices invoice)
    {
        if (invoice.Status != "Draft") throw new BusinessException("يمكن ترحيل الفواتير في حالة مسودة فقط.");
        foreach (var g in invoice.PurchaseInvoiceItems.GroupBy(i => i.ProductID))
        {
            _db.StockMovements.Add(new StockMovements
            {
                ProductID = g.Key, WarehouseID = invoice.WarehouseID, MovementDate = invoice.InvoiceDate,
                MovementType = "Purchase", QuantityIn = g.Sum(i => i.Quantity), QuantityOut = 0,
                ReferenceType = "PurchaseInvoice", ReferenceID = invoice.PurchaseInvoiceID,
                Notes = invoice.InvoiceNumber, CreatedAt = DateTime.Now
            });
        }
        invoice.Status = "Posted";
        _audit.Add("Post", "PurchaseInvoices", invoice.InvoiceNumber, $"Total {invoice.TotalAmount}");
    }

    public async Task CancelAsync(int id)
    {
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.PurchaseInvoices.Include(i => i.PurchaseInvoiceItems).FirstOrDefaultAsync(i => i.PurchaseInvoiceID == id)
                      ?? throw new BusinessException("الفاتورة غير موجودة.");
        if (invoice.Status == "Cancelled") throw new BusinessException("الفاتورة ملغاة بالفعل.");
        if (await _db.PurchasePayments.AnyAsync(p => p.PurchaseInvoiceID == id))
            throw new BusinessException("لا يمكن إلغاء فاتورة عليها مدفوعات.");

        if (invoice.Status == "Posted")
        {
            foreach (var g in invoice.PurchaseInvoiceItems.GroupBy(i => i.ProductID))
            {
                var qty = g.Sum(i => i.Quantity);
                var balance = await _stock.BalanceAsync(g.Key, invoice.WarehouseID);
                if (balance < qty)
                    throw new BusinessException("لا يمكن الإلغاء: جزء من البضاعة صُرف بالفعل من المخزن.");
                _db.StockMovements.Add(new StockMovements
                {
                    ProductID = g.Key, WarehouseID = invoice.WarehouseID, MovementDate = DateTime.Now,
                    MovementType = "PurchaseReturn", QuantityIn = 0, QuantityOut = qty,
                    ReferenceType = "PurchaseInvoiceCancel", ReferenceID = invoice.PurchaseInvoiceID,
                    Notes = "إلغاء " + invoice.InvoiceNumber, CreatedAt = DateTime.Now
                });
            }
        }
        invoice.Status = "Cancelled";
        _audit.Add("Cancel", "PurchaseInvoices", invoice.InvoiceNumber);
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}

public class PaymentService
{
    private readonly SalesInventoryDbContext _db;
    private readonly NumberingService _numbers;
    private readonly AuditService _audit;
    public static readonly string[] Methods = { "Cash", "Card", "BankTransfer", "Other" };

    public PaymentService(SalesInventoryDbContext db, NumberingService numbers, AuditService audit)
    {
        _db = db; _numbers = numbers; _audit = audit;
    }

    public async Task<decimal> SalesOutstandingAsync(int invoiceId)
    {
        var inv = await _db.SalesInvoices.Where(i => i.SalesInvoiceID == invoiceId).Select(i => i.TotalAmount).FirstOrDefaultAsync();
        var paid = await _db.SalesReceipts.Where(r => r.SalesInvoiceID == invoiceId).SumAsync(r => (decimal?)r.Amount) ?? 0;
        return inv - paid;
    }

    public async Task<decimal> PurchaseOutstandingAsync(int invoiceId)
    {
        var inv = await _db.PurchaseInvoices.Where(i => i.PurchaseInvoiceID == invoiceId).Select(i => i.TotalAmount).FirstOrDefaultAsync();
        var paid = await _db.PurchasePayments.Where(r => r.PurchaseInvoiceID == invoiceId).SumAsync(r => (decimal?)r.Amount) ?? 0;
        return inv - paid;
    }

    private static void Validate(decimal amount, string method)
    {
        if (amount <= 0) throw new BusinessException("المبلغ يجب أن يكون أكبر من صفر.");
        if (amount != Money.R(amount)) throw new BusinessException("المبلغ يقبل رقمين عشريين كحد أقصى.");
        if (!Methods.Contains(method)) throw new BusinessException("طريقة الدفع غير صالحة.");
    }

    public async Task<int> AddReceiptAsync(int invoiceId, decimal amount, string method, DateTime date, string? notes)
    {
        Validate(amount, method);
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.SalesInvoices.FindAsync(invoiceId) ?? throw new BusinessException("الفاتورة غير موجودة.");
        if (invoice.Status != "Posted") throw new BusinessException("التحصيل متاح للفواتير المُرحّلة فقط.");
        var outstanding = await SalesOutstandingAsync(invoiceId);
        if (amount > outstanding) throw new BusinessException($"المبلغ أكبر من المتبقي على الفاتورة ({outstanding:#,##0.00}).");

        var receipt = new SalesReceipts
        {
            ReceiptNumber = await _numbers.NextAsync("RC", date),
            SalesInvoiceID = invoiceId, ReceiptDate = date, Amount = amount, PaymentMethod = method, Notes = notes
        };
        _db.SalesReceipts.Add(receipt);
        _audit.Add("Receipt", "SalesReceipts", receipt.ReceiptNumber, $"{invoice.InvoiceNumber} amount {amount}");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return receipt.SalesReceiptID;
    }

    public async Task<int> AddPaymentAsync(int invoiceId, decimal amount, string method, DateTime date, string? notes)
    {
        Validate(amount, method);
        await using var tx = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var invoice = await _db.PurchaseInvoices.FindAsync(invoiceId) ?? throw new BusinessException("الفاتورة غير موجودة.");
        if (invoice.Status != "Posted") throw new BusinessException("السداد متاح للفواتير المُرحّلة فقط.");
        var outstanding = await PurchaseOutstandingAsync(invoiceId);
        if (amount > outstanding) throw new BusinessException($"المبلغ أكبر من المتبقي على الفاتورة ({outstanding:#,##0.00}).");

        var payment = new PurchasePayments
        {
            PaymentNumber = await _numbers.NextAsync("PP", date),
            PurchaseInvoiceID = invoiceId, PaymentDate = date, Amount = amount, PaymentMethod = method, Notes = notes
        };
        _db.PurchasePayments.Add(payment);
        _audit.Add("Payment", "PurchasePayments", payment.PaymentNumber, $"{invoice.InvoiceNumber} amount {amount}");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
        return payment.PurchasePaymentID;
    }
}
