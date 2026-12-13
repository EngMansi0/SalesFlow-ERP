using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages.Reports;

public class IndexModel : PageModel
{
    private readonly ReportService _reports;
    public IndexModel(ReportService reports) => _reports = reports;

    [BindProperty(SupportsGet = true)] public string? Type { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    public ReportResult? Result { get; set; }
    public string Title(string key) => _reports.Title(key);

    protected async Task BuildAsync()
    {
        From ??= new DateTime(DateTime.Today.Year, 1, 1).AddYears(-1);
        To ??= DateTime.Today;
        if (!string.IsNullOrEmpty(Type) && ReportService.Keys.Contains(Type))
            Result = await _reports.BuildAsync(Type, From.Value, To.Value);
    }

    public virtual async Task<IActionResult> OnGetAsync()
    {
        await BuildAsync();
        return Page();
    }

    public async Task<IActionResult> OnGetCsvAsync()
    {
        await BuildAsync();
        if (Result == null) return NotFound();
        // UTF-8 with BOM so Excel shows Arabic text correctly.
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(Result.ToCsv())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", $"SalesFlow_{Type}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
    }
}

public class PrintModel : IndexModel
{
    public PrintModel(ReportService reports) : base(reports) { }
    public override async Task<IActionResult> OnGetAsync()
    {
        await BuildAsync();
        return Result == null ? RedirectToPage("Index") : Page();
    }
}
