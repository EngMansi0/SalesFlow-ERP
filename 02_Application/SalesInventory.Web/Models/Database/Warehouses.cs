using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Warehouses
{
    public int WarehouseID { get; set; }

    public string WarehouseCode { get; set; } = null!;

    public string WarehouseName { get; set; } = null!;

    public string? Location { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<PurchaseInvoices> PurchaseInvoices { get; set; } = new List<PurchaseInvoices>();

    public virtual ICollection<SalesInvoices> SalesInvoices { get; set; } = new List<SalesInvoices>();

    public virtual ICollection<StockMovements> StockMovements { get; set; } = new List<StockMovements>();
}
