using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class PurchaseInvoices
{
    public int PurchaseInvoiceID { get; set; }

    public string InvoiceNumber { get; set; } = null!;

    public int SupplierID { get; set; }

    public int WarehouseID { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal SubTotal { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal TaxAmount { get; set; }

    public decimal TotalAmount { get; set; }

    public string Status { get; set; } = null!;

    public string? Notes { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual ICollection<PurchaseInvoiceItems> PurchaseInvoiceItems { get; set; } = new List<PurchaseInvoiceItems>();

    public virtual ICollection<PurchasePayments> PurchasePayments { get; set; } = new List<PurchasePayments>();

    public virtual Suppliers Supplier { get; set; } = null!;

    public virtual Warehouses Warehouse { get; set; } = null!;
}
