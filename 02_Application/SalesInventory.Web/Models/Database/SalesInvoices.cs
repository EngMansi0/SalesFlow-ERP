using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class SalesInvoices
{
    public int SalesInvoiceID { get; set; }

    public string InvoiceNumber { get; set; } = null!;

    public int CustomerID { get; set; }

    public int WarehouseID { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual Customers Customer { get; set; } = null!;

    public virtual ICollection<SalesInvoiceItems> SalesInvoiceItems { get; set; } = new List<SalesInvoiceItems>();

    public virtual ICollection<SalesReceipts> SalesReceipts { get; set; } = new List<SalesReceipts>();

    public virtual Warehouses Warehouse { get; set; } = null!;
}
