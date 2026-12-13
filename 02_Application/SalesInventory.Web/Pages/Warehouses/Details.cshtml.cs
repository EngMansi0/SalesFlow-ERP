using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Warehouses;

public class DetailsModel : AppPageModel
{
    public DetailsModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public class Row { public int ProductID; public string Code = ""; public string Name = ""; public decimal Qty; public decimal Min; public decimal Value; }
    public Models.Database.Warehouses W { get; set; } = null!;
    public List<Row> Rows { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var w = await Db.Warehouses.FindAsync(id);
        if (w == null) return NotFound();
        W = w;
        Rows = await Db.StockMovements.Where(m => m.WarehouseID == id)
            .GroupBy(m => new { m.ProductID, m.Product.ProductCode, m.Product.ProductName, m.Product.MinimumStock, m.Product.PurchasePrice })
            .Select(g => new Row
            {
                ProductID = g.Key.ProductID, Code = g.Key.ProductCode, Name = g.Key.ProductName, Min = g.Key.MinimumStock,
                Qty = g.Sum(m => m.QuantityIn - m.QuantityOut),
                Value = g.Sum(m => m.QuantityIn - m.QuantityOut) * g.Key.PurchasePrice
            }).OrderBy(r => r.Code).ToListAsync();
        return Page();
    }
}
