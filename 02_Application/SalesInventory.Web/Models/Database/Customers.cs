using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class Customers
{
    public int CustomerID { get; set; }

    public string CustomerCode { get; set; } = null!;

    public string CustomerName { get; set; } = null!;

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? Address { get; set; }

    public decimal OpeningBalance { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<SalesInvoices> SalesInvoices { get; set; } = new List<SalesInvoices>();
}
