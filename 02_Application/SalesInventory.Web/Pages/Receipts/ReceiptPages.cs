using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Receipts;

public class PayRow
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public DateTime Date { get; set; }
    public int InvoiceId { get; set; }
    public string Invoice { get; set; } = "";
    public string Party { get; set; } = "";
    public string Method { get; set; } = "";
    public decimal Amount { get; set; }
}

public class PayForm
{
    [Range(1, int.MaxValue, ErrorMessage = "اختر الفاتورة")] public int InvoiceID { get; set; }
    [Range(typeof(decimal), "0.01", "999999999999", ErrorMessage = "المبلغ يجب أن يكون أكبر من صفر")] public decimal Amount { get; set; }
    [Required] public string Method { get; set; } = "Cash";
    public DateTime Date { get; set; } = DateTime.Today;
    [StringLength(500)] public string? Notes { get; set; }
}

public record OpenInvoice(int Id, string Number, string Party, decimal Total, decimal Outstanding);

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Method { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<PayRow> Data { get; set; } = new();
    public decimal Sum { get; set; }
    public decimal Outstanding { get; set; }

    public async Task OnGetAsync()
    {
        var q = Db.SalesReceipts.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(r => r.ReceiptNumber.Contains(Q) || r.SalesInvoice.InvoiceNumber.Contains(Q) || r.SalesInvoice.Customer.CustomerName.Contains(Q));
        if (!string.IsNullOrEmpty(Method)) q = q.Where(r => r.PaymentMethod == Method);
        if (From.HasValue) q = q.Where(r => r.ReceiptDate >= From.Value.Date);
        if (To.HasValue) q = q.Where(r => r.ReceiptDate < To.Value.Date.AddDays(1));
        Sum = await q.SumAsync(r => (decimal?)r.Amount) ?? 0;
        var posted = Db.SalesInvoices.Where(i => i.Status == "Posted");
        Outstanding = (await posted.SumAsync(i => (decimal?)i.TotalAmount) ?? 0) - (await posted.SelectMany(i => i.SalesReceipts).SumAsync(r => (decimal?)r.Amount) ?? 0);
        Data = await q.OrderByDescending(r => r.ReceiptDate).ThenByDescending(r => r.SalesReceiptID).Select(r => new PayRow
        {
            Id = r.SalesReceiptID, Number = r.ReceiptNumber, Date = r.ReceiptDate, InvoiceId = r.SalesInvoiceID, Invoice = r.SalesInvoice.InvoiceNumber,
            Party = r.SalesInvoice.Customer.CustomerName, Method = r.PaymentMethod, Amount = r.Amount
        }).ToPagedAsync(P);
    }
}

public class CreateModel : AppPageModel
{
    private readonly PaymentService _pay;
    public CreateModel(SalesInventoryDbContext db, Lang lang, AuditService audit, PaymentService pay) : base(db, lang, audit) { _pay = pay; }

    [BindProperty] public PayForm Input { get; set; } = new();
    public List<OpenInvoice> Open { get; set; } = new();

    private async Task LoadAsync()
    {
        Open = (await Db.SalesInvoices.Where(i => i.Status == "Posted")
                .Select(i => new { i.SalesInvoiceID, i.InvoiceNumber, i.Customer.CustomerName, i.TotalAmount, Paid = i.SalesReceipts.Sum(r => (decimal?)r.Amount) ?? 0 })
                .Where(i => i.TotalAmount > i.Paid).OrderBy(i => i.InvoiceNumber).ToListAsync())
            .Select(i => new OpenInvoice(i.SalesInvoiceID, i.InvoiceNumber, i.CustomerName, i.TotalAmount, i.TotalAmount - i.Paid)).ToList();
    }

    public async Task<IActionResult> OnGetAsync(int? invoiceId)
    {
        if (!Can(Perms.Receipts)) return Forbid();
        await LoadAsync();
        if (invoiceId.HasValue && Open.FirstOrDefault(o => o.Id == invoiceId) is { } inv) { Input.InvoiceID = inv.Id; Input.Amount = inv.Outstanding; }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Can(Perms.Receipts)) return Forbid();
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        try
        {
            var id = await _pay.AddReceiptAsync(Input.InvoiceID, Input.Amount, Input.Method, Input.Date, Input.Notes);
            Ok("تم تسجيل سند القبض.", "Receipt recorded.");
            return RedirectToPage("Print", new { id });
        }
        catch (BusinessException ex)
        {
            Db.ChangeTracker.Clear();
            ModelState.AddModelError(string.Empty, ex.Message);
            await LoadAsync();
            return Page();
        }
    }
}

public class PrintModel : AppPageModel
{
    public PrintModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }
    public Models.Database.SalesReceipts R { get; set; } = null!;
    public decimal Remaining { get; set; }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var r = await Db.SalesReceipts.Include(x => x.SalesInvoice).ThenInclude(i => i.Customer).FirstOrDefaultAsync(x => x.SalesReceiptID == id);
        if (r == null) return NotFound();
        R = r;
        Remaining = r.SalesInvoice.TotalAmount - (await Db.SalesReceipts.Where(x => x.SalesInvoiceID == r.SalesInvoiceID).SumAsync(x => x.Amount));
        return Page();
    }
}
