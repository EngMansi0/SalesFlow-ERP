using System;
using System.Collections.Generic;

namespace SalesInventory.Web.Models.Database;

public partial class PurchasePayments
{
    public int PurchasePaymentID { get; set; }

    public string PaymentNumber { get; set; } = null!;

    public int PurchaseInvoiceID { get; set; }

    public DateTime PaymentDate { get; set; }

    public decimal Amount { get; set; }

    public string PaymentMethod { get; set; } = null!;

    public string? Notes { get; set; }

    public virtual PurchaseInvoices PurchaseInvoice { get; set; } = null!;
}
