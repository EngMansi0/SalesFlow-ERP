using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

var builder = WebApplication.CreateBuilder(args);

// Machine-specific settings (connection string, first admin) written by setup.ps1; never committed to Git.
builder.Configuration.AddJsonFile("appsettings.Local.json", optional: true, reloadOnChange: false);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException("DefaultConnection is missing from appsettings.json.");
}

builder.Services.AddDbContext<SalesInventoryDbContext>(options => options.UseSqlServer(connectionString));

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
        options.Cookie.Name = "SalesFlow.Auth";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new Microsoft.AspNetCore.Authorization.AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(Perms.AdminOnly, p => p.RequireRole(Roles.Administrator));
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Account/AccessDenied");
    options.Conventions.AllowAnonymousToPage("/Error");
    options.Conventions.AuthorizeFolder("/Users", Perms.AdminOnly);
}).AddMvcOptions(o => o.Filters.Add<BusinessExceptionFilter>());

builder.Services.AddAntiforgery(o =>
{
    o.Cookie.Name = "SalesFlow.Csrf";
    o.Cookie.SameSite = SameSiteMode.Strict;
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Lang>();
builder.Services.AddScoped<AuditService>();
builder.Services.AddScoped<StockService>();
builder.Services.AddScoped<NumberingService>();
builder.Services.AddScoped<SalesService>();
builder.Services.AddScoped<PurchaseService>();
builder.Services.AddScoped<PaymentService>();
builder.Services.AddScoped<DashboardService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<UserService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Error", "?code={0}");

app.Use(async (context, next) =>
{
    context.Response.Headers["X-Content-Type-Options"] = "nosniff";
    context.Response.Headers["X-Frame-Options"] = "DENY";
    context.Response.Headers["Referrer-Policy"] = "same-origin";
    await next();
});

app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapGet("/diagnostics/database", async (SalesInventoryDbContext db) =>
    {
        var connected = await db.Database.CanConnectAsync();
        return Results.Json(new { Database = "SalesInventoryDB", Connected = connected, Status = connected ? "ONLINE" : "UNAVAILABLE" });
    }).AllowAnonymous();
}

app.MapGet("/lang/{code}", (string code, string? returnUrl, HttpContext ctx) =>
{
    var value = code == "en" ? "en" : "ar";
    ctx.Response.Cookies.Append(Lang.CookieName, value, new CookieOptions
    {
        Expires = DateTimeOffset.UtcNow.AddYears(1),
        HttpOnly = true,
        SameSite = SameSiteMode.Lax,
        IsEssential = true
    });
    var target = !string.IsNullOrEmpty(returnUrl) && returnUrl.StartsWith('/') && !returnUrl.StartsWith("//") ? returnUrl : "/";
    return Results.LocalRedirect(target);
}).AllowAnonymous();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages().WithStaticAssets();

using (var scope = app.Services.CreateScope())
{
    var users = scope.ServiceProvider.GetRequiredService<UserService>();
    await users.EnsureSeedAdminAsync(app.Configuration);
}

app.Run();

public partial class Program { }
