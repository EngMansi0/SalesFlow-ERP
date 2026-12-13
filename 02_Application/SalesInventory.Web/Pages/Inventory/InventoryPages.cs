using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Inventory;

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row
    {
        public int ProductID { get; set; }
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public string Category { get; set; } = "";
        public string Warehouse { get; set; } = "";
        public decimal In { get; set; }
        public decimal Out { get; set; }
        public decimal Qty => In - Out;
        public decimal Min { get; set; }
        public decimal Cost { get; set; }
        public decimal Value => Qty * Cost;
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public int? WarehouseId { get; set; }
    [BindProperty(SupportsGet = true)] public bool Low { get; set; }
    public List<Row> Rows { get; set; } = new();
    public List<SelectListItem> WarehouseList { get; set; } = new();

    public async Task OnGetAsync()
    {
        WarehouseList = await WarehousesAsync(WarehouseId);
        var q = Db.StockMovements.AsQueryable();
        if (WarehouseId.HasValue) q = q.Where(m => m.WarehouseID == WarehouseId);
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(m => m.Product.ProductName.Contains(Q) || m.Product.ProductCode.Contains(Q));
        Rows = await q.GroupBy(m => new { m.ProductID, m.Product.ProductCode, m.Product.ProductName, Cat = m.Product.Category.CategoryName, m.Warehouse.WarehouseName, m.Product.MinimumStock, m.Product.PurchasePrice })
            .Select(g => new Row
            {
                ProductID = g.Key.ProductID, Code = g.Key.ProductCode, Name = g.Key.ProductName, Category = g.Key.Cat, Warehouse = g.Key.WarehouseName,
                In = g.Sum(m => m.QuantityIn), Out = g.Sum(m => m.QuantityOut), Min = g.Key.MinimumStock, Cost = g.Key.PurchasePrice
            }).OrderBy(r => r.Code).ThenBy(r => r.Warehouse).ToListAsync();
        if (Low) Rows = Rows.Where(r => r.Qty <= r.Min).ToList();
    }
}

public class MovementsModel : AppPageModel
{
    public MovementsModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row
    {
        public int Id { get; set; }
        public DateTime Date { get; set; }
        public int ProductID { get; set; }
        public string Product { get; set; } = "";
        public string Warehouse { get; set; } = "";
        public string Type { get; set; } = "";
        public decimal In { get; set; }
        public decimal Out { get; set; }
        public string? RefType { get; set; }
        public int? RefId { get; set; }
        public string? Notes { get; set; }
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    [BindProperty(SupportsGet = true)] public int? WarehouseId { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<Row> Data { get; set; } = new();
    public List<SelectListItem> WarehouseList { get; set; } = new();
    public static readonly string[] Types = { "Opening", "Purchase", "Sale", "SalesReturn", "PurchaseReturn", "AdjustmentIn", "AdjustmentOut" };

    public async Task OnGetAsync()
    {
        WarehouseList = await WarehousesAsync(WarehouseId);
        var q = Db.StockMovements.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(m => m.Product.ProductName.Contains(Q) || m.Product.ProductCode.Contains(Q) || (m.Notes != null && m.Notes.Contains(Q)));
        if (!string.IsNullOrEmpty(Type)) q = q.Where(m => m.MovementType == Type);
        if (WarehouseId.HasValue) q = q.Where(m => m.WarehouseID == WarehouseId);
        if (From.HasValue) q = q.Where(m => m.MovementDate >= From.Value.Date);
        if (To.HasValue) q = q.Where(m => m.MovementDate < To.Value.Date.AddDays(1));
        Data = await q.OrderByDescending(m => m.MovementDate).ThenByDescending(m => m.StockMovementID).Select(m => new Row
        {
            Id = m.StockMovementID, Date = m.MovementDate, ProductID = m.ProductID, Product = m.Product.ProductName, Warehouse = m.Warehouse.WarehouseName,
            Type = m.MovementType, In = m.QuantityIn, Out = m.QuantityOut, RefType = m.ReferenceType, RefId = m.ReferenceID, Notes = m.Notes
        }).ToPagedAsync(P, 20);
    }
}

public class AdjustModel : AppPageModel
{
    private readonly StockService _stock;
    public AdjustModel(SalesInventoryDbContext db, Lang lang, AuditService audit, StockService stock) : base(db, lang, audit) { _stock = stock; }

    public class Form
    {
        [Range(1, int.MaxValue, ErrorMessage = "اختر الصنف")] public int ProductID { get; set; }
        [Range(1, int.MaxValue, ErrorMessage = "اختر المخزن")] public int WarehouseID { get; set; }
        [Required] public string Type { get; set; } = "AdjustmentIn";
        [Range(typeof(decimal), "0.001", "99999999", ErrorMessage = "الكمية يجب أن تكون أكبر من صفر")] public decimal Quantity { get; set; }
        [Required(ErrorMessage = "اكتب سبب التسوية"), StringLength(400)] public string Notes { get; set; } = "";
    }

    [BindProperty] public Form Input { get; set; } = new();
    public List<SelectListItem> ProductList { get; set; } = new();
    public List<SelectListItem> WarehouseList { get; set; } = new();
    public List<MovementsModel.Row> Recent { get; set; } = new();

    private async Task LoadAsync()
    {
        ProductList = await Db.Products.Where(p => p.IsActive).OrderBy(p => p.ProductCode)
            .Select(p => new SelectListItem(p.ProductCode + " · " + p.ProductName, p.ProductID.ToString())).ToListAsync();
        WarehouseList = await WarehousesAsync(Input.WarehouseID);
        Recent = await Db.StockMovements.Where(m => m.ReferenceType == "Manual").OrderByDescending(m => m.StockMovementID).Take(10)
            .Select(m => new MovementsModel.Row { Id = m.StockMovementID, Date = m.MovementDate, ProductID = m.ProductID, Product = m.Product.ProductName, Warehouse = m.Warehouse.WarehouseName, Type = m.MovementType, In = m.QuantityIn, Out = m.QuantityOut, Notes = m.Notes })
            .ToListAsync();
    }

    public async Task<IActionResult> OnGetAsync(int? productId)
    {
        if (!Can(Perms.AdjustStock)) return Forbid();
        Input.ProductID = productId ?? 0;
        Input.WarehouseID = await Db.Warehouses.Where(w => w.IsActive).Select(w => w.WarehouseID).FirstOrDefaultAsync();
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Can(Perms.AdjustStock)) return Forbid();
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        try
        {
            await _stock.AdjustAsync(Input.ProductID, Input.WarehouseID, Input.Type, Input.Quantity, Input.Notes.Trim(), Audit);
        }
        catch (BusinessException ex)
        {
            Db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadAsync();
            return Page();
        }
        Ok("تم تسجيل حركة المخزون.", "Stock movement recorded.");
        return RedirectToPage(new { productId = Input.ProductID });
    }
}
