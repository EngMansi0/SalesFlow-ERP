using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Products
{
    public int ProductID { get; set; }

    public string ProductCode { get; set; } = null!;

    public string ProductName { get; set; } = null!;

    public string? Barcode { get; set; }

    public int CategoryID { get; set; }

    public int UnitID { get; set; }

    public decimal PurchasePrice { get; set; }

    public decimal SalePrice { get; set; }

    public decimal MinimumStock { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Categories Category { get; set; } = null!;

    public virtual ICollection<PurchaseInvoiceItems> PurchaseInvoiceItems { get; set; } = new List<PurchaseInvoiceItems>();

    public virtual ICollection<SalesInvoiceItems> SalesInvoiceItems { get; set; } = new List<SalesInvoiceItems>();

    public virtual ICollection<StockMovements> StockMovements { get; set; } = new List<StockMovements>();

    public virtual Units Unit { get; set; } = null!;
}
