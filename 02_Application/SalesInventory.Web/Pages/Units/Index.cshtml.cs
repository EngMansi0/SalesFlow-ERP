using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Units;

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row { public int Id; public string Code = ""; public string Name = ""; public string? Symbol; public bool Active; public int Products; }
    public class Form
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "الكود مطلوب"), StringLength(20)] public string Code { get; set; } = "";
        [Required(ErrorMessage = "الاسم مطلوب"), StringLength(50)] public string Name { get; set; } = "";
        [StringLength(15)] public string? Symbol { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    [BindProperty] public Form Input { get; set; } = new();
    public PagedResult<Row> Data { get; set; } = new();
    public bool Editing => Input.Id > 0;

    public async Task OnGetAsync(int? edit)
    {
        await LoadAsync();
        if (edit.HasValue && await Db.Units.FindAsync(edit.Value) is { } u)
            Input = new Form { Id = u.UnitID, Code = u.UnitCode, Name = u.UnitName, Symbol = u.UnitSymbol, IsActive = u.IsActive };
    }

    private async Task LoadAsync()
    {
        var q = Db.Units.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(c => c.UnitName.Contains(Q) || c.UnitCode.Contains(Q));
        Data = await q.OrderBy(c => c.UnitCode)
            .Select(c => new Row { Id = c.UnitID, Code = c.UnitCode, Name = c.UnitName, Symbol = c.UnitSymbol, Active = c.IsActive, Products = c.Products.Count })
            .ToPagedAsync(P);
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        Input.Code = Input.Code?.Trim().ToUpperInvariant() ?? ""; Input.Name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }

        Models.Database.Units entity;
        if (Input.Id == 0) { entity = new Models.Database.Units(); Db.Units.Add(entity); }
        else entity = await Db.Units.FindAsync(Input.Id) ?? throw new BusinessException("الوحدة غير موجودة.");
        entity.UnitCode = Input.Code; entity.UnitName = Input.Name; entity.UnitSymbol = Input.Symbol?.Trim(); entity.IsActive = Input.IsActive;
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "Units", Input.Code);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("الكود أو الاسم مستخدم من قبل.", "Code or name already exists."));
            await LoadAsync(); return Page();
        }
        Ok("تم حفظ الوحدة.", "Unit saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        var u = await Db.Units.FindAsync(id);
        if (u == null) return NotFound();
        u.IsActive = !u.IsActive;
        Audit.Add(u.IsActive ? "Activate" : "Deactivate", "Units", u.UnitCode);
        await Db.SaveChangesAsync();
        Ok("تم تحديث حالة الوحدة.", "Unit status updated.");
        return RedirectToPage(new { Q, p = P });
    }
}
