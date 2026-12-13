using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class PurchaseInvoiceItems
{
    public int PurchaseInvoiceItemID { get; set; }

    public int PurchaseInvoiceID { get; set; }

    public int ProductID { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal? LineTotal { get; set; }

    public virtual Products Product { get; set; } = null!;

    public virtual PurchaseInvoices PurchaseInvoice { get; set; } = null!;
}
