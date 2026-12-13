using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class SalesReceipts
{
    public int SalesReceiptID { get; set; }

    public string ReceiptNumber { get; set; } = null!;

    public int SalesInvoiceID { get; set; }

    public DateTime ReceiptDate { get; set; }

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public string? Notes { get; set; }

    public virtual SalesInvoices SalesInvoice { get; set; } = null!;
}
