using System.Globalization;
using System.Security.Claims;

namespace SalesInventory.Web.Infrastructure;

/// <summary>Arabic (RTL) / English (LTR) switch, stored in a cookie.</summary>
public class Lang
{
    public const string CookieName = "SalesFlow.Lang";
    private readonly IHttpContextAccessor _http;

    public Lang(IHttpContextAccessor http) => _http = http;

    public bool IsAr => _http.HttpContext?.Request.Cookies[CookieName] != "en";
    public string Code => IsAr ? "ar" : "en";
    public string Dir => IsAr ? "rtl" : "ltr";
    public string T(string ar, string en) => IsAr ? ar : en;

    public string Money(decimal value) => value.ToString("#,##0.00", CultureInfo.InvariantCulture);
    public string Qty(decimal value) => value.ToString("#,##0.###", CultureInfo.InvariantCulture);
    public string Date(DateTime value) => value.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    public string DateTimeText(DateTime value) => value.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
    public string Currency => T("ج.م", "EGP");

    public string Status(string status) => status switch
    {
        "Draft" => T("مسودة", "Draft"),
        "Posted" => T("مُرحّلة", "Posted"),
        "Cancelled" => T("ملغاة", "Cancelled"),
        _ => status
    };

    public string Method(string method) => method switch
    {
        "Cash" => T("نقدي", "Cash"),
        "Card" => T("بطاقة", "Card"),
        "BankTransfer" => T("تحويل بنكي", "Bank transfer"),
        "Other" => T("أخرى", "Other"),
        _ => method
    };

    public string Movement(string type) => type switch
    {
        "Opening" => T("رصيد افتتاحي", "Opening"),
        "Purchase" => T("شراء", "Purchase"),
        "Sale" => T("بيع", "Sale"),
        "AdjustmentIn" => T("تسوية إضافة", "Adjustment in"),
        "AdjustmentOut" => T("تسوية صرف", "Adjustment out"),
        "SalesReturn" => T("مرتجع / إلغاء بيع", "Sales return"),
        "PurchaseReturn" => T("مرتجع / إلغاء شراء", "Purchase return"),
        _ => type
    };

    public string Role(string role) => role switch
    {
        Roles.Administrator => T("مدير النظام", "Administrator"),
        Roles.SalesManager => T("مدير المبيعات", "Sales Manager"),
        Roles.SalesEmployee => T("موظف مبيعات", "Sales Employee"),
        Roles.InventoryManager => T("مدير المخازن", "Inventory Manager"),
        Roles.PurchasingManager => T("مدير المشتريات", "Purchasing Manager"),
        Roles.Accountant => T("محاسب", "Accountant"),
        Roles.Viewer => T("مشاهد", "Viewer"),
        _ => role
    };
}

public static class Roles
{
    public const string Administrator = "Administrator";
    public const string SalesManager = "SalesManager";
    public const string SalesEmployee = "SalesEmployee";
    public const string InventoryManager = "InventoryManager";
    public const string PurchasingManager = "PurchasingManager";
    public const string Accountant = "Accountant";
    public const string Viewer = "Viewer";

    public static readonly string[] All =
    {
        Administrator, SalesManager, SalesEmployee, InventoryManager, PurchasingManager, Accountant, Viewer
    };
}

/// <summary>Who may change what. Every authenticated user may view.</summary>
public static class Perms
{
    public const string AdminOnly = "AdminOnly";

    public static readonly string[] ManageProducts = { Roles.Administrator, Roles.InventoryManager };
    public static readonly string[] ManageCustomers = { Roles.Administrator, Roles.SalesManager, Roles.SalesEmployee };
    public static readonly string[] ManageSuppliers = { Roles.Administrator, Roles.PurchasingManager };
    public static readonly string[] CreateSales = { Roles.Administrator, Roles.SalesManager, Roles.SalesEmployee };
    public static readonly string[] PostSales = { Roles.Administrator, Roles.SalesManager };
    public static readonly string[] Purchase = { Roles.Administrator, Roles.PurchasingManager };
    public static readonly string[] Receipts = { Roles.Administrator, Roles.Accountant, Roles.SalesManager };
    public static readonly string[] Payments = { Roles.Administrator, Roles.Accountant, Roles.PurchasingManager };
    public static readonly string[] AdjustStock = { Roles.Administrator, Roles.InventoryManager };

    public static bool Can(ClaimsPrincipal user, string[] roles) => roles.Any(user.IsInRole);
}

public static class Money
{
    public static decimal R(decimal value) => Math.Round(value, 2, MidpointRounding.AwayFromZero);
}

public class PagedResult<T>
{
    public List<T> Items { get; init; } = new();
    public int Page { get; init; }
    public int PageSize { get; init; }
    public int Total { get; init; }
    public int Pages => Math.Max(1, (int)Math.Ceiling(Total / (double)PageSize));
}

public static class PagingExtensions
{
    public static async Task<PagedResult<T>> ToPagedAsync<T>(this IQueryable<T> query, int page, int pageSize = 15)
    {
        page = Math.Max(1, page);
        var total = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.CountAsync(query);
        var items = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions
            .ToListAsync(query.Skip((page - 1) * pageSize).Take(pageSize));
        return new PagedResult<T> { Items = items, Page = page, PageSize = pageSize, Total = total };
    }
}

/// <summary>Business-rule violation with a message that is safe to show to the user.</summary>
public class BusinessException : Exception
{
    public BusinessException(string message) : base(message) { }
}

public static class ClaimsExtensions
{
    public static string UserName(this ClaimsPrincipal user) => user.Identity?.Name ?? "system";
    public static string FullName(this ClaimsPrincipal user) => user.FindFirst("FullName")?.Value ?? user.UserName();
    public static string RoleName(this ClaimsPrincipal user) => user.FindFirst(ClaimTypes.Role)?.Value ?? "";
}
