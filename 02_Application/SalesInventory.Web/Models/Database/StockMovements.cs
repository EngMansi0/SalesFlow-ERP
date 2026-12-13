using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class StockMovements
{
    public int StockMovementID { get; set; }

    public int ProductID { get; set; }

    public int WarehouseID { get; set; }

    public DateTime MovementDate { get; set; }

    public string MovementType { get; set; } = null!;

    public decimal QuantityIn { get; set; }

    public decimal QuantityOut { get; set; }

    public string? ReferenceType { get; set; }

    public int? ReferenceID { get; set; }

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Products Product { get; set; } = null!;

    public virtual Warehouses Warehouse { get; set; } = null!;
}
