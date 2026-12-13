using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages;

/// <summary>Common helpers for every business page.</summary>
public abstract class AppPageModel : PageModel
{
    protected readonly SalesInventoryDbContext Db;
    protected readonly Lang L;
    protected readonly AuditService Audit;

    protected AppPageModel(SalesInventoryDbContext db, Lang lang, AuditService audit)
    {
        Db = db; L = lang; Audit = audit;
    }

    public bool Can(string[] roles) => Perms.Can(User, roles);

    protected void Ok(string ar, string en) => TempData["Success"] = L.T(ar, en);
    protected void Fail(string message) => TempData["Error"] = message;

    /// <summary>True when the exception is a unique-key violation (SQL error 2601/2627).</summary>
    protected static bool IsDuplicate(DbUpdateException ex) =>
        ex.InnerException is Microsoft.Data.SqlClient.SqlException sql && (sql.Number == 2601 || sql.Number == 2627);

    protected async Task<List<SelectListItem>> CategoriesAsync(int? selected = null) =>
        await Db.Categories.Where(c => c.IsActive || c.CategoryID == selected).OrderBy(c => c.CategoryName)
            .Select(c => new SelectListItem(c.CategoryName, c.CategoryID.ToString(), c.CategoryID == selected)).ToListAsync();

    protected async Task<List<SelectListItem>> UnitsAsync(int? selected = null) =>
        await Db.Units.Where(c => c.IsActive || c.UnitID == selected).OrderBy(c => c.UnitName)
            .Select(c => new SelectListItem(c.UnitName, c.UnitID.ToString(), c.UnitID == selected)).ToListAsync();

    protected async Task<List<SelectListItem>> WarehousesAsync(int? selected = null) =>
        await Db.Warehouses.Where(c => c.IsActive || c.WarehouseID == selected).OrderBy(c => c.WarehouseName)
            .Select(c => new SelectListItem(c.WarehouseName, c.WarehouseID.ToString(), c.WarehouseID == selected)).ToListAsync();

    protected async Task<List<SelectListItem>> CustomersAsync(int? selected = null) =>
        await Db.Customers.Where(c => c.IsActive || c.CustomerID == selected).OrderBy(c => c.CustomerName)
            .Select(c => new SelectListItem(c.CustomerCode + " · " + c.CustomerName, c.CustomerID.ToString(), c.CustomerID == selected)).ToListAsync();

    protected async Task<List<SelectListItem>> SuppliersAsync(int? selected = null) =>
        await Db.Suppliers.Where(c => c.IsActive || c.SupplierID == selected).OrderBy(c => c.SupplierName)
            .Select(c => new SelectListItem(c.SupplierCode + " · " + c.SupplierName, c.SupplierID.ToString(), c.SupplierID == selected)).ToListAsync();
}
