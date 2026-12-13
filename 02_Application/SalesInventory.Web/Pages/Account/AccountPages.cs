using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SalesInventory.Web.Data;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Account;

public class LogoutModel : PageModel
{
    public IActionResult OnGet() => RedirectToPage("/Index");

    public async Task<IActionResult> OnPostAsync()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToPage("/Account/Login");
    }
}

public class AccessDeniedModel : PageModel
{
    public void OnGet() { }
}

[Authorize]
public class ChangePasswordModel : PageModel
{
    private readonly SalesInventoryDbContext _db;
    private readonly UserService _users;
    private readonly AuditService _audit;

    public ChangePasswordModel(SalesInventoryDbContext db, UserService users, AuditService audit) { _db = db; _users = users; _audit = audit; }

    [BindProperty, Required, DataType(DataType.Password)] public string Current { get; set; } = "";
    [BindProperty, Required, StringLength(100, MinimumLength = 8), DataType(DataType.Password)] public string NewPassword { get; set; } = "";
    [BindProperty, Required, Compare(nameof(NewPassword)), DataType(DataType.Password)] public string Confirm { get; set; } = "";

    public void OnGet() { }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) return Page();
        var user = await _users.ValidateAsync(User.Identity!.Name!, Current);
        if (user == null) { ModelState.AddModelError(string.Empty, "كلمة المرور الحالية غير صحيحة."); return Page(); }
        user.PasswordHash = _users.Hash(user, NewPassword);
        _audit.Add("ChangePassword", "AppUsers", user.UserID);
        await _db.SaveChangesAsync();
        TempData["Success"] = "تم تغيير كلمة المرور.";
        return RedirectToPage("/Index");
    }
}
