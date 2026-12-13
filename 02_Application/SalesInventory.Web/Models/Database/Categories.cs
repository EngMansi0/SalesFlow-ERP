using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Categories
{
    public int CategoryID { get; set; }

    public string CategoryCode { get; set; } = null!;

    public string CategoryName { get; set; } = null!;

    public string? Description { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<Products> Products { get; set; } = new List<Products>();
}
