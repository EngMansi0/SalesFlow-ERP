using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Models.Database;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Categories;

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row { public int Id; public string Code = ""; public string Name = ""; public string? Description; public bool Active; public int Products; }
    public class Form
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "الكود مطلوب"), StringLength(20)] public string Code { get; set; } = "";
        [Required(ErrorMessage = "الاسم مطلوب"), StringLength(100)] public string Name { get; set; } = "";
        [StringLength(250)] public string? Description { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    [BindProperty] public Form Input { get; set; } = new();
    public PagedResult<Row> Data { get; set; } = new();
    public bool Editing => Input.Id > 0;

    public async Task OnGetAsync(int? edit)
    {
        await LoadAsync();
        if (edit.HasValue)
        {
            var c = await Db.Categories.FindAsync(edit.Value);
            if (c != null) Input = new Form { Id = c.CategoryID, Code = c.CategoryCode, Name = c.CategoryName, Description = c.Description, IsActive = c.IsActive };
        }
        else Input.Code = NumberingService.NextCode("CAT", await Db.Categories.Select(c => c.CategoryCode).ToListAsync());
    }

    private async Task LoadAsync()
    {
        var q = Db.Categories.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(c => c.CategoryName.Contains(Q) || c.CategoryCode.Contains(Q));
        if (Status == "active") q = q.Where(c => c.IsActive); else if (Status == "inactive") q = q.Where(c => !c.IsActive);
        Data = await q.OrderBy(c => c.CategoryCode)
            .Select(c => new Row { Id = c.CategoryID, Code = c.CategoryCode, Name = c.CategoryName, Description = c.Description, Active = c.IsActive, Products = c.Products.Count })
            .ToPagedAsync(P);
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        Input.Code = Input.Code?.Trim().ToUpperInvariant() ?? ""; Input.Name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }

        Models.Database.Categories entity;
        if (Input.Id == 0) { entity = new Models.Database.Categories { CreatedAt = DateTime.Now }; Db.Categories.Add(entity); }
        else entity = await Db.Categories.FindAsync(Input.Id) ?? throw new BusinessException("التصنيف غير موجود.");
        entity.CategoryCode = Input.Code; entity.CategoryName = Input.Name; entity.Description = Input.Description; entity.IsActive = Input.IsActive;
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "Categories", Input.Code);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("الكود أو الاسم مستخدم من قبل.", "Code or name already exists."));
            await LoadAsync(); return Page();
        }
        Ok("تم حفظ التصنيف.", "Category saved.");
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!Can(Perms.ManageProducts)) return Forbid();
        var c = await Db.Categories.FindAsync(id);
        if (c == null) return NotFound();
        c.IsActive = !c.IsActive;
        Audit.Add(c.IsActive ? "Activate" : "Deactivate", "Categories", c.CategoryCode);
        await Db.SaveChangesAsync();
        Ok(c.IsActive ? "تم تفعيل التصنيف." : "تم إيقاف التصنيف.", c.IsActive ? "Category activated." : "Category deactivated.");
        return RedirectToPage(new { Q, Status, p = P });
    }
}
