using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SalesInventory.Web.Data;
using SalesInventory.Web.Infrastructure;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Suppliers;

public class PartyForm
{
    public int Id { get; set; }
    [Required(ErrorMessage = "الكود مطلوب"), StringLength(30)] public string Code { get; set; } = "";
    [Required(ErrorMessage = "الاسم مطلوب"), StringLength(150)] public string Name { get; set; } = "";
    [StringLength(30), RegularExpression(@"^[0-9+\-\s()]*$", ErrorMessage = "رقم هاتف غير صالح")] public string? Phone { get; set; }
    [StringLength(150), EmailAddress(ErrorMessage = "بريد إلكتروني غير صالح")] public string? Email { get; set; }
    [StringLength(250)] public string? Address { get; set; }
    [Range(typeof(decimal), "0", "999999999999", ErrorMessage = "الرصيد الافتتاحي لا يكون سالبًا")] public decimal OpeningBalance { get; set; }
    public bool IsActive { get; set; } = true;
}

public class PartyRow
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public bool Active { get; set; }
    public decimal Balance { get; set; }
    public int Invoices { get; set; }
}

public class IndexModel : AppPageModel
{
    public IndexModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public string? Status { get; set; }
    [BindProperty(SupportsGet = true, Name = "p")] public int P { get; set; } = 1;
    public PagedResult<PartyRow> Data { get; set; } = new();

    public async Task OnGetAsync()
    {
        var q = Db.Suppliers.AsQueryable();
        if (!string.IsNullOrWhiteSpace(Q)) q = q.Where(c => c.SupplierName.Contains(Q) || c.SupplierCode.Contains(Q) || (c.Phone != null && c.Phone.Contains(Q)));
        if (Status == "active") q = q.Where(c => c.IsActive); else if (Status == "inactive") q = q.Where(c => !c.IsActive);
        Data = await q.OrderBy(c => c.SupplierCode).Select(c => new PartyRow
        {
            Id = c.SupplierID, Code = c.SupplierCode, Name = c.SupplierName, Phone = c.Phone, Email = c.Email, Active = c.IsActive,
            Invoices = c.PurchaseInvoices.Count(i => i.Status == "Posted"),
            Balance = c.OpeningBalance
                      + (c.PurchaseInvoices.Where(i => i.Status == "Posted").Sum(i => (decimal?)i.TotalAmount) ?? 0)
                      - (c.PurchaseInvoices.SelectMany(i => i.PurchasePayments).Sum(r => (decimal?)r.Amount) ?? 0)
        }).ToPagedAsync(P);
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!Can(Perms.ManageSuppliers)) return Forbid();
        var c = await Db.Suppliers.FindAsync(id);
        if (c == null) return NotFound();
        c.IsActive = !c.IsActive;
        Audit.Add(c.IsActive ? "Activate" : "Deactivate", "Suppliers", c.SupplierCode);
        await Db.SaveChangesAsync();
        Ok("تم تحديث حالة المورد.", "Supplier status updated.");
        return RedirectToPage(new { Q, Status, p = P });
    }
}

public class EditModel : AppPageModel
{
    public EditModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    [BindProperty] public PartyForm Input { get; set; } = new();

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        if (!Can(Perms.ManageSuppliers)) return Forbid();
        if (id.HasValue)
        {
            var c = await Db.Suppliers.FindAsync(id.Value);
            if (c == null) return NotFound();
            Input = new PartyForm { Id = c.SupplierID, Code = c.SupplierCode, Name = c.SupplierName, Phone = c.Phone, Email = c.Email, Address = c.Address, OpeningBalance = c.OpeningBalance, IsActive = c.IsActive };
        }
        else Input.Code = NumberingService.NextCode("SUP", await Db.Suppliers.Select(c => c.SupplierCode).ToListAsync());
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!Can(Perms.ManageSuppliers)) return Forbid();
        Input.Code = Input.Code?.Trim().ToUpperInvariant() ?? ""; Input.Name = Input.Name?.Trim() ?? "";
        if (!ModelState.IsValid) return Page();

        Models.Database.Suppliers c;
        if (Input.Id == 0) { c = new Models.Database.Suppliers { CreatedAt = DateTime.Now }; Db.Suppliers.Add(c); }
        else c = await Db.Suppliers.FindAsync(Input.Id) ?? throw new BusinessException("المورد غير موجود.");
        c.SupplierCode = Input.Code; c.SupplierName = Input.Name; c.Phone = Input.Phone?.Trim(); c.Email = Input.Email?.Trim();
        c.Address = Input.Address?.Trim(); c.OpeningBalance = Money.R(Input.OpeningBalance); c.IsActive = Input.IsActive;
        Audit.Add(Input.Id == 0 ? "Create" : "Update", "Suppliers", Input.Code);
        try { await Db.SaveChangesAsync(); }
        catch (DbUpdateException ex) when (IsDuplicate(ex))
        {
            ModelState.AddModelError(string.Empty, L.T("كود المورد مستخدم من قبل.", "Supplier code already exists."));
            return Page();
        }
        Ok("تم حفظ بيانات المورد.", "Supplier saved.");
        return RedirectToPage("Details", new { id = c.SupplierID });
    }
}

public class DetailsModel : AppPageModel
{
    public DetailsModel(SalesInventoryDbContext db, Lang lang, AuditService audit) : base(db, lang, audit) { }

    public record Line(DateTime Date, string Doc, string Kind, decimal Debit, decimal Credit, int? InvoiceId);
    public Models.Database.Suppliers S { get; set; } = null!;
    public List<Line> Statement { get; set; } = new();
    public decimal Sales { get; set; }
    public decimal Paid { get; set; }
    public decimal Balance => S.OpeningBalance + Sales - Paid;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var c = await Db.Suppliers.FindAsync(id);
        if (c == null) return NotFound();
        S = c;
        var invoices = await Db.PurchaseInvoices.Where(i => i.SupplierID == id && i.Status == "Posted")
            .Select(i => new Line(i.InvoiceDate, i.InvoiceNumber, "inv", i.TotalAmount, 0, i.PurchaseInvoiceID)).ToListAsync();
        var payments = await Db.PurchasePayments.Where(r => r.PurchaseInvoice.SupplierID == id)
            .Select(r => new Line(r.PaymentDate, r.PaymentNumber, "rec", 0, r.Amount, r.PurchaseInvoiceID)).ToListAsync();
        Statement = invoices.Concat(payments).OrderBy(l => l.Date).ThenBy(l => l.Doc).ToList();
        Sales = invoices.Sum(i => i.Debit);
        Paid = payments.Sum(r => r.Credit);
        return Page();
    }
}
