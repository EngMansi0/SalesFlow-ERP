using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Purchases;

public class DocRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public string Party { get; set; } = "";
    public string Warehouse { get; set; } = "";
    public DateTime Date { get; set; }
    public decimal Total { get; set; }
    public decimal Paid { get; set; }
    public string Status { get; set; } = "";
}

public record ProductOption(int Id, string Code, string Name, decimal Price, decimal Stock);

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<DocRow> Data { get; set; } = new();
    public decimal SumTotal { get; set; }
    public decimal SumPaid { get; set; }

    public async Task OnGetAsync()
    {
        var q = Db.PurchaseInvoices.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(i => i.InvoiceNumber.Contains(Q) || i.Supplier.SupplierName.Contains(Q));
        if (!string.IsNullOrEmpty(Status)) q = q.Where(i => i.Status == Status);
        if (From.HasValue) q = q.Where(i => i.InvoiceDate >= From.Value.Date);
        if (To.HasValue) q = q.Where(i => i.InvoiceDate < To.Value.Date.AddDays(1));
        var posted = q.Where(i => i.Status == "Posted");
        SumTotal = await posted.SumAsync(i => (decimal?)i.TotalAmount) ?? 0;
        SumPaid = await posted.SelectMany(i => i.PurchasePayments).SumAsync(r => (decimal?)r.Amount) ?? 0;
        Data = await q.OrderByDescending(i => i.InvoiceDate).ThenByDescending(i => i.PurchaseInvoiceID).Select(i => new DocRow
        {
            Id = i.PurchaseInvoiceID, Number = i.InvoiceNumber, Party = i.Supplier.SupplierName, Warehouse = i.Warehouse.WarehouseName,
            Date = i.InvoiceDate, Total = i.TotalAmount, Status = i.Status,
            Paid = i.PurchasePayments.Sum(r => (decimal?)r.Amount) ?? 0
        }).ToPagedAsync(P);
    }
}

public class CreateModel : AppPageModel
{
    private readonly PurchaseService _purch;
    public CreateModel(SalesInventoryDbContext db, Lang lang, AuditService audit, PurchaseService purch) : base(db, lang, audit) { _purch = purch; }

    [BindProperty] public InvoiceInput Input { get; set; } = new() { TaxRate = 14 };
    public List<SelectListItem> PartyList { get; set; } = new();
    public List<SelectListItem> WarehouseList { get; set; } = new();
    public List<ProductOption> ProductOptions { get; set; } = new();

    private async Task ListsAsync()
    {
        PartyList = await SuppliersAsync(Input.PartyID);
        WarehouseList = await WarehousesAsync(Input.WarehouseID);
        var stock = await Db.StockMovements.Where(m => m.WarehouseID == Input.WarehouseID || Input.WarehouseID == 0)
            .GroupBy(m => m.ProductID).Select(g => new { g.Key, Qty = g.Sum(m => m.QuantityIn - m.QuantityOut) }).ToDictionaryAsync(x => x.Key, x => x.Qty);
        ProductOptions = (await Db.Products.Where(p => p.IsActive).OrderBy(p => p.ProductCode)
                .Select(p => new { p.ProductID, p.ProductCode, p.ProductName, p.PurchasePrice }).ToListAsync())
            .Select(p => new ProductOption(p.ProductID, p.ProductCode, p.ProductName, p.PurchasePrice, stock.GetValueOrDefault(p.ProductID))).ToList();
    }

    public async Task<IActionResult> OnGetAsync(int? supplierId)
    {
        if (!Can(Perms.Purchase)) return Forbid();
        Input.PartyID = supplierId ?? 0;
        Input.WarehouseID = await Db.Warehouses.Where(w => w.IsActive).OrderBy(w => w.WarehouseID).Select(w => w.WarehouseID).FirstOrDefaultAsync();
        await ListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string? mode)
    {
        if (!Can(Perms.Purchase)) return Forbid();
        var post = mode == "post";
        if (post && !Can(Perms.Purchase)) return Forbid();
        Input.Lines = Input.Lines.Where(l => l.ProductID > 0).ToList();
        try
        {
            if (Input.PartyID <= 0) throw new BusinessException(L.T("اختر المورد.", "Select a supplier."));
            var id = await _purch.CreateAsync(Input, post);
            Ok(post ? "تم حفظ الفاتورة وترحيلها وإضافة الكميات إلى المخزون." : "تم حفظ الفاتورة كمسودة.",
               post ? "Invoice saved and posted; stock was reduced." : "Invoice saved as draft.");
            return RedirectToPage("Details", new { id });
        }
        catch (BusinessException ex)
        {
            Db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty, ex.Message);
            await ListsAsync();
            return Page();
        }
    }
}

public class DetailsModel : AppPageModel
{
    private readonly PurchaseService _purch;
    public DetailsModel(SalesInventoryDbContext db, Lang lang, AuditService audit, PurchaseService purch) : base(db, lang, audit) { _purch = purch; }

    public Models.Database.PurchaseInvoices Inv { get; set; } = null!;
    public decimal Paid => Inv.PurchasePayments.Sum(r => r.Amount);
    public decimal Outstanding => Inv.Status == "Posted" ? Inv.TotalAmount - Paid : 0;
    public decimal TaxRate => Inv.SubTotal - Inv.DiscountAmount == 0 ? 0 : Math.Round(Inv.TaxAmount * 100 / (Inv.SubTotal - Inv.DiscountAmount), 2);

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var inv = await Db.PurchaseInvoices.Include(i => i.Supplier).Include(i => i.Warehouse)
            .Include(i => i.PurchaseInvoiceItems).ThenInclude(x => x.Product).ThenInclude(p => p.Unit)
            .Include(i => i.PurchasePayments).AsSplitQuery().FirstOrDefaultAsync(i => i.PurchaseInvoiceID == id);
        if (inv == null) return NotFound();
        Inv = inv;
        return Page();
    }

    public async Task<IActionResult> OnPostPostAsync(int id)
    {
        if (!Can(Perms.Purchase)) return Forbid();
        await _purch.PostAsync(id);
        Ok("تم ترحيل الفاتورة وإضافة الكميات إلى المخزون.", "Invoice posted; stock increased.");
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCancelAsync(int id)
    {
        if (!Can(Perms.Purchase)) return Forbid();
        await _purch.CancelAsync(id);
        Ok("تم إلغاء الفاتورة وعكس حركة المخزون (إن كانت مُرحّلة).", "Invoice cancelled; stock reversed if it was posted.");
        return RedirectToPage(new { id });
    }
}

public class PrintModel : DetailsModel
{
    public PrintModel(SalesInventoryDbContext db, Lang lang, AuditService audit, PurchaseService purch) : base(db, lang, audit, purch) { }
}
