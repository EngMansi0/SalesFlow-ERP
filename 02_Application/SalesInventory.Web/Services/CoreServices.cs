using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Models.Database;

namespace SalesInventory.Web.Services;

public class AuditService
{
    private readonly SalesInventoryDbContext _db;
    private readonly IHttpContextAccessor _http;

    public AuditService(SalesInventoryDbContext db, IHttpContextAccessor http)
    {
        _db = db;
        _http = http;
    }

    /// <summary>Adds an audit row to the current unit of work; the caller saves it with its own changes.</summary>
    public void Add(string action, string entity, object? entityId, string? details = null)
    {
        var user = _http.HttpContext?.User.Identity?.Name ?? "system";
        _db.AuditLogs.Add(new AuditLogs
        {
            UserName = user.Length > 50 ? user[..50] : user,
            Action = action,
            EntityName = entity,
            EntityID = entityId?.ToString(),
            Details = details is { Length: > 1000 } ? details[..1000] : details,
            CreatedAt = DateTime.Now
        });
    }
}

public class NumberingService
{
    private readonly SalesInventoryDbContext _db;
    public NumberingService(SalesInventoryDbContext db) => _db = db;

    /// <summary>Next document number such as SI-2026-00001. Call inside the posting transaction.</summary>
    public async Task<string> NextAsync(string prefix, DateTime date)
    {
        var stem = $"{prefix}-{date.Year}-";
        IQueryable<string> numbers = prefix switch
        {
            "SI" => _db.SalesInvoices.Select(x => x.InvoiceNumber),
            "PI" => _db.PurchaseInvoices.Select(x => x.InvoiceNumber),
            "RC" => _db.SalesReceipts.Select(x => x.ReceiptNumber),
            "PP" => _db.PurchasePayments.Select(x => x.PaymentNumber),
            _ => throw new ArgumentOutOfRangeException(nameof(prefix))
        };
        var last = await numbers.Where(n => n.StartsWith(stem)).OrderByDescending(n => n).FirstOrDefaultAsync();
        var seq = 1;
        if (last != null && int.TryParse(last[stem.Length..], out var n)) seq = n + 1;
        return $"{stem}{seq:00000}";
    }

    /// <summary>Suggested next master-data code, e.g. CUS-004. The user may change it.</summary>
    public static string NextCode(string prefix, IEnumerable<string> existing)
    {
        var max = 0;
        foreach (var code in existing)
        {
            if (code.StartsWith(prefix + "-") && int.TryParse(code[(prefix.Length + 1)..], out var n) && n > max) max = n;
        }
        return $"{prefix}-{max + 1:000}";
    }
}

public record StockRow(int ProductID, int WarehouseID, decimal Quantity);

public class StockService
{
    private readonly SalesInventoryDbContext _db;
    public StockService(SalesInventoryDbContext db) => _db = db;

    public async Task<decimal> BalanceAsync(int productId, int warehouseId) =>
        await _db.StockMovements
            .Where(m => m.ProductID == productId && m.WarehouseID == warehouseId)
            .SumAsync(m => (decimal?)(m.QuantityIn - m.QuantityOut)) ?? 0m;

    public async Task<Dictionary<int, decimal>> ProductTotalsAsync(int? warehouseId = null)
    {
        var q = _db.StockMovements.AsQueryable();
        if (warehouseId.HasValue) q = q.Where(m => m.WarehouseID == warehouseId);
        return await q.GroupBy(m => m.ProductID)
            .Select(g => new { g.Key, Qty = g.Sum(m => m.QuantityIn - m.QuantityOut) })
            .ToDictionaryAsync(x => x.Key, x => x.Qty);
    }

    public async Task<List<StockRow>> BalancesAsync() =>
        await _db.StockMovements
            .GroupBy(m => new { m.ProductID, m.WarehouseID })
            .Select(g => new StockRow(g.Key.ProductID, g.Key.WarehouseID, g.Sum(m => m.QuantityIn - m.QuantityOut)))
            .ToListAsync();

    /// <summary>Inventory value at each product's current purchase price.</summary>
    public async Task<decimal> InventoryValueAsync()
    {
        var value = await (from m in _db.StockMovements
                           join p in _db.Products on m.ProductID equals p.ProductID
                           select (m.QuantityIn - m.QuantityOut) * p.PurchasePrice).SumAsync(v => (decimal?)v);
        return Money.R(value ?? 0);
    }

    public async Task<int> LowStockCountAsync()
    {
        var totals = await ProductTotalsAsync();
        var products = await _db.Products.Where(p => p.IsActive).Select(p => new { p.ProductID, p.MinimumStock }).ToListAsync();
        return products.Count(p => (totals.TryGetValue(p.ProductID, out var q) ? q : 0) <= p.MinimumStock);
    }

    /// <summary>Opening balance or manual adjustment. Stock-out adjustments cannot make the balance negative.</summary>
    public async Task AdjustAsync(int productId, int warehouseId, string type, decimal quantity, string? notes, AuditService audit)
    {
        if (type is not ("Opening" or "AdjustmentIn" or "AdjustmentOut"))
            throw new BusinessException("نوع الحركة غير صالح.");
        if (quantity <= 0) throw new BusinessException("الكمية يجب أن تكون أكبر من صفر.");

        await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
        var product = await _db.Products.FindAsync(productId) ?? throw new BusinessException("الصنف غير موجود.");
        var warehouse = await _db.Warehouses.FindAsync(warehouseId) ?? throw new BusinessException("المخزن غير موجود.");
        if (!product.IsActive || !warehouse.IsActive) throw new BusinessException("الصنف أو المخزن غير نشط.");

        if (type == "AdjustmentOut")
        {
            var balance = await BalanceAsync(productId, warehouseId);
            if (balance < quantity)
                throw new BusinessException($"الرصيد المتاح ({balance:0.###}) أقل من الكمية المطلوب صرفها.");
        }

        var isIn = type != "AdjustmentOut";
        _db.StockMovements.Add(new StockMovements
        {
            ProductID = productId,
            WarehouseID = warehouseId,
            MovementDate = DateTime.Now,
            MovementType = type,
            QuantityIn = isIn ? quantity : 0,
            QuantityOut = isIn ? 0 : quantity,
            ReferenceType = "Manual",
            Notes = notes,
            CreatedAt = DateTime.Now
        });
        audit.Add("StockAdjust", "StockMovements", productId, $"{type} {quantity:0.###} @WH{warehouseId}");
        await _db.SaveChangesAsync();
        await tx.CommitAsync();
    }
}

public class UserService
{
    private readonly SalesInventoryDbContext _db;
    private readonly PasswordHasher<AppUsers> _hasher = new();

    public UserService(SalesInventoryDbContext db) => _db = db;

    public string Hash(AppUsers user, string password) => _hasher.HashPassword(user, password);

    public async Task<AppUsers?> ValidateAsync(string userName, string password)
    {
        var user = await _db.AppUsers.FirstOrDefaultAsync(u => u.UserName == userName);
        if (user == null || !user.IsActive) return null;
        var result = _hasher.VerifyHashedPassword(user, user.PasswordHash, password);
        if (result == PasswordVerificationResult.Failed) return null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded) user.PasswordHash = Hash(user, password);
        user.LastLoginAt = DateTime.Now;
        await _db.SaveChangesAsync();
        return user;
    }

    public static ClaimsPrincipal ToPrincipal(AppUsers user)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.UserID.ToString()),
            new(ClaimTypes.Name, user.UserName),
            new(ClaimTypes.Role, user.Role),
            new("FullName", user.FullName)
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, Microsoft.AspNetCore.Authentication.Cookies.CookieAuthenticationDefaults.AuthenticationScheme));
    }

    /// <summary>Creates the first administrator from configuration when the AppUsers table is empty.</summary>
    public async Task EnsureSeedAdminAsync(IConfiguration config)
    {
        if (await _db.AppUsers.AnyAsync()) return;
        var userName = config["SeedAdmin:UserName"];
        var password = config["SeedAdmin:Password"];
        if (string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password)) return;

        var user = new AppUsers
        {
            UserName = userName,
            FullName = config["SeedAdmin:FullName"] ?? "System Administrator",
            Role = Roles.Administrator,
            IsActive = true,
            CreatedAt = DateTime.Now
        };
        user.PasswordHash = Hash(user, password);
        _db.AppUsers.Add(user);
        _db.AuditLogs.Add(new AuditLogs { UserName = "system", Action = "SeedAdmin", EntityName = "AppUsers", EntityID = userName, CreatedAt = DateTime.Now });
        await _db.SaveChangesAsync();
    }
}
