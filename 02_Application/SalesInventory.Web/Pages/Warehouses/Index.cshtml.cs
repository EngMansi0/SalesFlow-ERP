using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Warehouses;

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row { public int Id; public string Code = ""; public string Name = ""; public string? Location; public bool Active; public decimal Units; public decimal Value; }
    public class Form
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "الكود مطلوب"), StringLength(20)] public string Code { get; set; } = "";
        [Required(ErrorMessage = "الاسم مطلوب"), StringLength(100)] public string Name { get; set; } = "";
        [StringLength(200)] public string? Location { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [BindProperty] public Form Input { get; set; } = new();
    public List<Row> Rows { get; set; } = new();
    public bool Editing => Input.Id > 0;

    public async Task OnGetAsync(int? edit)
    {
        await LoadAsync();
        if (edit.HasValue && await Db.Warehouses.FindAsync(edit.Value) is { } w)
            Input = new Form { Id = w.WarehouseID, Code = w.WarehouseCode, Name = w.WarehouseName, Location = w.Location, IsActive = w.IsActive };
        else Input.Code = NumberingService.NextCode("WH", await Db.Warehouses.Select(c => c.WarehouseCode).ToListAsync());
    }

    private async Task LoadAsync()
    {
        Rows = await Db.Warehouses.OrderBy(w => w.WarehouseCode).Select(w => new Row
        {
            Id = w.WarehouseID, Code = w.WarehouseCode, Name = w.WarehouseName, Location = w.Location, Active = w.IsActive,
            Units = w.StockMovements.Sum(m => (decimal?)(m.QuantityIn - m.QuantityOut)) ?? 0,
            Value = w.StockMovements.Sum(m => (decimal?)((m.QuantityIn - m.QuantityOut) * m.Product.PurchasePrice)) ?? 0
        }).ToListAsync();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        Input.Code = Input.Code?.Trim().ToUpperInvariant() ?? ""; Input.Name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }

        Models.Database.Warehouses entity;
        if (Input.Id == 0) { entity = new Models.Database.Warehouses { CreatedAt = DateTime.Now }; Db.Warehouses.Add(entity); }
        else entity = await Db.Warehouses.FindAsync(Input.Id) ?? throw new BusinessException("المخزن غير موجود.");
        entity.WarehouseCode = Input.Code; entity.WarehouseName = Input.Name; entity.Location = Input.Location; entity.IsActive = Input.IsActive;
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "Warehouses", Input.Code);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("كود المخزن مستخدم من قبل.", "Warehouse code already exists."));
            await LoadAsync(); return Page();
        }
        Ok("تم حفظ المخزن.", "Warehouse saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        var w = await Db.Warehouses.FindAsync(id);
        if (w == null) return NotFound();
        w.IsActive = !w.IsActive;
        Audit.Add(w.IsActive ? "Activate" : "Deactivate", "Warehouses", w.WarehouseCode);
        await Db.SaveChangesAsync();
        Ok("تم تحديث حالة المخزن.", "Warehouse status updated.");
        return RedirectToPage();
    }
}
