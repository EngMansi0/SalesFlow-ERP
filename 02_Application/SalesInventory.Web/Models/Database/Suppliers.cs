using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Suppliers
{
    public int SupplierID { get; set; }

    public string SupplierCode { get; set; } = null!;

    public string SupplierName { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public decimal OpeningBalance { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<PurchaseInvoices> PurchaseInvoices { get; set; } = new List<PurchaseInvoices>();
}
