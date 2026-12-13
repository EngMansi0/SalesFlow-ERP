using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Units
{
    public int UnitID { get; set; }

    public string UnitCode { get; set; } = null!;

    public string UnitName { get; set; } = null!;

    public string? UnitSymbol { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<Products> Products { get; set; } = new List<Products>();
}
