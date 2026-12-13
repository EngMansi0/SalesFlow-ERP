using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Account;

public class LoginModel : PageModel
{
    private readonly UserService _users;
    private readonly AuditService _audit;
    private readonly Data.SalesInventoryDbContext _db;

    public LoginModel(UserService users, AuditService audit, Data.SalesInventoryDbContext db) { _users = users; _audit = audit; _db = db; }

    [BindProperty, Required, StringLength(50)] public string UserName { get; set; } = "";
    [BindProperty, Required, StringLength(100), DataType(DataType.Password)] public string Password { get; set; } = "";
    [BindProperty(SupportsGet = true)] public string? ReturnUrl { get; set; }
    public string? Error { get; set; }

    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true) return LocalRedirect(SafeReturn());
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { Error = "أدخل اسم المستخدم وكلمة المرور."; return Page(); }

        var user = await _users.ValidateAsync(UserName.Trim(), Password);
        if (user == null)
        {
            _audit.Add("LoginFailed", "AppUsers", UserName.Trim());
            await _db.SaveChangesAsync();
            Error = "اسم المستخدم أو كلمة المرور غير صحيحة.";
            return Page();
        }

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, UserService.ToPrincipal(user));
        _db.AuditLogs.Add(new Models.Database.AuditLogs { UserName = user.UserName, Action = "Login", EntityName = "AppUsers", EntityID = user.UserID.ToString(), CreatedAt = DateTime.Now });
        await _db.SaveChangesAsync();
        return LocalRedirect(SafeReturn());
    }

    private string SafeReturn() => !string.IsNullOrEmpty(ReturnUrl) && Url.IsLocalUrl(ReturnUrl) ? ReturnUrl : "/";
}
