using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Models.Database;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Users;

// The whole /Users folder is restricted to the AdminOnly policy in Program.cs.
public class IndexModel : AppPageModel
{
    private readonly UserService _users;
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit, UserService users) : base(db, lang, audit) { _users = users; }

    public class Form
    {
        public int Id { get; set; }
        [Required(ErrorMessage = "اسم المستخدم مطلوب"), StringLength(50), RegularExpression(@"^[A-Za-z0-9._-]+$", ErrorMessage = "حروف إنجليزية وأرقام فقط")] public string UserName { get; set; } = "";
        [Required(ErrorMessage = "الاسم الكامل مطلوب"), StringLength(100)] public string FullName { get; set; } = "";
        [Required] public string Role { get; set; } = Roles.SalesEmployee;
        [StringLength(100, MinimumLength = 8, ErrorMessage = "كلمة المرور 8 أحرف على الأقل")] public string? Password { get; set; }
        public bool IsActive { get; set; } = true;
    }

    [BindProperty] public Form Input { get; set; } = new();
    public List<AppUsers> List { get; set; } = new();
    public bool Editing => Input.Id > 0;

    private async Task LoadAsync() => List = await Db.AppUsers.OrderBy(u => u.UserName).ToListAsync();

    public async Task OnGetAsync(int? edit)
    {
        await LoadAsync();
        if (edit.HasValue && List.FirstOrDefault(u => u.UserID == edit) is { } u)
            Input = new Form { Id = u.UserID, UserName = u.UserName, FullName = u.FullName, Role = u.Role, IsActive = u.IsActive };
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (!Roles.All.Contains(Input.Role)) ModelState.AddModelError("Input.Role", "دور غير صالح");
        if (Input.Id == 0 && string.IsNullOrEmpty(Input.Password)) ModelState.AddModelError("Input.Password", L.T("كلمة المرور مطلوب للمستخدم الجديد", "Password is required for a new user"));
        var self = Input.Id.ToString() == User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (self && (!Input.IsActive || Input.Role != Roles.Administrator))
            ModelState.AddModelError(string.Empty, L.T("لا يمكنك إيقاف حسابك أو إزالة صلاحية المدير عن نفسك.", "You cannot deactivate yourself or remove your own admin role."));
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }

        AppUsers u;
        if (Input.Id == 0) { u = new AppUsers { CreatedAt = DateTime.Now, PasswordHash = "" }; Db.AppUsers.Add(u); }
        else u = await Db.AppUsers.FindAsync(Input.Id) ?? throw new BusinessException("المستخدم غير موجود.");
        u.UserName = Input.UserName.Trim(); u.FullName = Input.FullName.Trim(); u.Role = Input.Role; u.IsActive = Input.IsActive;
        if (!string.IsNullOrEmpty(Input.Password)) u.PasswordHash = _users.Hash(u, Input.Password);
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "AppUsers", u.UserName, $"Role {u.Role}{(string.IsNullOrEmpty(Input.Password) ? "" : ", password set")}");
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("اسم المستخدم مستخدم من قبل.", "User name already exists."));
            await LoadAsync(); return Page();
        }
        Ok("تم حفظ المستخدم.", "User saved.");
        return RedirectToPage();
    }
}

public class AuditModel : AppPageModel
{
    public AuditModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<AuditLogs> Data { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = Db.AuditLogs.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(a => a.UserName.Contains(Q) || a.Action.Contains(Q) || a.EntityName.Contains(Q) || (a.EntityID != null && a.EntityID.Contains(Q)));
        Data = await q.OrderByDescending(a => a.AuditLogID).ToPagedAsync(P, 25);
    }
}
