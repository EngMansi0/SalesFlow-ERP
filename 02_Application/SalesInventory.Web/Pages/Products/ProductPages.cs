using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Products;

public class ProductRow
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Barcode { get; set; }
    public string Category { get; set; } = "";
    public string Unit { get; set; } = "";
    public decimal Purchase { get; set; }
    public decimal Sale { get; set; }
    public decimal Min { get; set; }
    public decimal Stock { get; set; }
    public bool Active { get; set; }
}

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? CategoryId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true)] public string? Sort { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<ProductRow> Data { get; set; } = new();
    public List<SelectListItem> CategoryList { get; set; } = new();

    public async Task OnGetAsync()
    {
        CategoryList = await Db.Categories.OrderBy(c => c.CategoryName).Select(c => new SelectListItem(c.CategoryName, c.CategoryID.ToString())).ToListAsync();
        var q = Db.Products.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(p => p.ProductName.Contains(Q) || p.ProductCode.Contains(Q) || (p.Barcode != null && p.Barcode.Contains(Q)));
        if (CategoryId.HasValue) q = q.Where(p => p.CategoryID == CategoryId);
        if (Status == "active") q = q.Where(p => p.IsActive); else if (Status == "inactive") q = q.Where(p => !p.IsActive);

        var rows = q.Select(p => new ProductRow
        {
            Id = p.ProductID, Code = p.ProductCode, Name = p.ProductName, Barcode = p.Barcode, Category = p.Category.CategoryName, Unit = p.Unit.UnitName,
            Purchase = p.PurchasePrice, Sale = p.SalePrice, Min = p.MinimumStock, Active = p.IsActive,
            Stock = p.StockMovements.Sum(m => (decimal?)(m.QuantityIn - m.QuantityOut)) ?? 0
        });
        if (Status == "low") rows = rows.Where(r => r.Stock <= r.Min);
        rows = Sort switch
        {
            "name" => rows.OrderBy(r => r.Name),
            "stock" => rows.OrderBy(r => r.Stock),
            "price" => rows.OrderByDescending(r => r.Sale),
            _ => rows.OrderBy(r => r.Code)
        };
        Data = await rows.ToPagedAsync(P);
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        var p = await Db.Products.FindAsync(id);
        if (p == null) return NotFound();
        p.IsActive = !p.IsActive;
        Audit.Add(p.IsActive ? "Activate" : "Deactivate", "Products", p.ProductCode);
        await Db.SaveChangesAsync();
        Ok("تم تحديث حالة الصنف.", "Product status updated.");
        return RedirectToPage(new { Q, CategoryId, Status, Sort, p = P });
    }
}

public class EditModel : AppPageModel
{
    public EditModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Form
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "الكود مطلوب"), StringLength(30)] public string Code { get; set; } = "";
        [Required(ErrorMessage = "الاسم مطلوب"), StringLength(150)] public string Name { get; set; } = "";
        [StringLength(50)] public string? Barcode { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "اختر التصنيف")] public int CategoryID { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "اختر الوحدة")] public int UnitID { get; set; }
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "سعر غير صالح")] public decimal PurchasePrice { get; set; }
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "سعر غير صالح")] public decimal SalePrice { get; set; }
        [Range(typeof(decimal), "0", "999999999", ErrorMessage = "قيمة غير صالحة")] public decimal MinimumStock { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [BindProperty] public Form Input { get; set; } = new();
    public List<SelectListItem> CategoryList { get; set; } = new();
    public List<SelectListItem> UnitList { get; set; } = new();

    private async Task ListsAsync()
    {
        CategoryList = await CategoriesAsync(Input.CategoryID);
        UnitList = await UnitsAsync(Input.UnitID);
    }

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        if (id.HasValue)
        {
            var p = await Db.Products.FindAsync(id.Value);
            if (p == null) return NotFound();
            Input = new Form { Id = p.ProductID, Code = p.ProductCode, Name = p.ProductName, Barcode = p.Barcode, CategoryID = p.CategoryID, UnitID = p.UnitID, PurchasePrice = p.PurchasePrice, SalePrice = p.SalePrice, MinimumStock = p.MinimumStock, IsActive = p.IsActive };
        }
        else Input.Code = NumberingService.NextCode("PRD", await Db.Products.Select(c => c.ProductCode).ToListAsync());
        await ListsAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        Input.Code = Input.Code?.Trim().ToUpperInvariant() ?? ""; Input.Name = Input.Name?.Trim() ?? "";
        Input.Barcode = string.IsNullOrWhiteSpace(Input.Barcode) ? null : Input.Barcode.Trim();
        if (Input.SalePrice < Input.PurchasePrice)
            ModelState.AddModelError("Input.SalePrice", L.T("سعر البيع أقل من سعر الشراء.", "Sale price is below purchase price."));
        if (!ModelState.IsValid) { await ListsAsync(); return Page(); }

        Models.Database.Products p;
        if (Input.Id == 0) { p = new Models.Database.Products { CreatedAt = DateTime.Now }; Db.Products.Add(p); }
        else p = await Db.Products.FindAsync(Input.Id) ?? throw new BusinessException("الصنف غير موجود.");
        p.ProductCode = Input.Code; p.ProductName = Input.Name; p.Barcode = Input.Barcode; p.CategoryID = Input.CategoryID; p.UnitID = Input.UnitID;
        p.PurchasePrice = Money.R(Input.PurchasePrice); p.SalePrice = Money.R(Input.SalePrice); p.MinimumStock = Input.MinimumStock; p.IsActive = Input.IsActive;
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "Products", Input.Code);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("كود الصنف أو الباركود مستخدم من قبل.", "Product code or barcode already exists."));
            await ListsAsync(); return Page();
        }
        Ok("تم حفظ الصنف.", "Product saved.");
        return RedirectToPage("Details", new { id = p.ProductID });
    }
}

public class DetailsModel : AppPageModel
{
    private readonly StockService _stock;
    public DetailsModel(SalesInventoryDbContext db, Lang lang, AuditService audit, StockService stock) : base(db, lang, audit) { _stock = stock; }

    public record CardLine(DateTime Date, string Type, string Warehouse, string? Ref, int? RefId, decimal In, decimal Out, string? Notes);
    public record WhLine(string Warehouse, decimal Qty);
    public Models.Database.Products Pr { get; set; } = null!;
    public List<CardLine> Card { get; set; } = new();
    public List<WhLine> ByWarehouse { get; set; } = new();
    public decimal Stock => ByWarehouse.Sum(w => w.Qty);
    public decimal SoldQty { get; set; }
    public decimal SoldValue { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var p = await Db.Products.Include(x => x.Category).Include(x => x.Unit).FirstOrDefaultAsync(x => x.ProductID == id);
        if (p == null) return NotFound();
        Pr = p;
        Card = await Db.StockMovements.Where(m => m.ProductID == id).OrderBy(m => m.MovementType == "Opening" ? 0 : 1).ThenBy(m => m.MovementDate).ThenBy(m => m.StockMovementID)
            .Select(m => new CardLine(m.MovementDate, m.MovementType, m.Warehouse.WarehouseName, m.ReferenceType, m.ReferenceID, m.QuantityIn, m.QuantityOut, m.Notes)).ToListAsync();
        ByWarehouse = await Db.StockMovements.Where(m => m.ProductID == id).GroupBy(m => m.Warehouse.WarehouseName)
            .Select(g => new WhLine(g.Key, g.Sum(m => m.QuantityIn - m.QuantityOut))).ToListAsync();
        var sold = Db.SalesInvoiceItems.Where(i => i.ProductID == id && i.SalesInvoice.Status == "Posted");
        SoldQty = await sold.SumAsync(i => (decimal?)i.Quantity) ?? 0;
        SoldValue = await sold.SumAsync(i => (decimal?)i.LineTotal) ?? 0;
        return Page();
    }

    public static string RefLink(string? type, int? id) => type switch
    {
        "SalesInvoice" or "SalesInvoiceCancel" => $"/Sales/Details/{id}",
        "PurchaseInvoice" or "PurchaseInvoiceCancel" => $"/Purchases/Details/{id}",
        _ => ""
    };
}
