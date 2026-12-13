using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class SalesInvoiceItems
{
    public int SalesInvoiceItemID { get; set; }

    public int SalesInvoiceID { get; set; }

    public int ProductID { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal? LineTotal { get; set; }

    public virtual Products Product { get; set; } = null!;

    public virtual SalesInvoices SalesInvoice { get; set; } = null!;
}
