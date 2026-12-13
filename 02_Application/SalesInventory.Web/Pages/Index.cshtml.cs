using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SalesInventory.Web.Services;

namespace SalesInventory.Web.Pages;

public class IndexModel : PageModel
{
    private readonly DashboardService _dash;
    public IndexModel(DashboardService dash) => _dash = dash;

    [BindProperty(SupportsGet = true)] public DateTime? From { get; set; }
    [BindProperty(SupportsGet = true)] public DateTime? To { get; set; }
    [BindProperty(SupportsGet = true)] public string? Range { get; set; }
    public DashboardData D { get; set; } = new();

    public async Task OnGetAsync()
    {
        var today = DateTime.Today;
        (DateTime from, DateTime to) = Range switch
        {
            "month" => (new DateTime(today.Year, today.Month, 1), today),
            "quarter" => (today.AddMonths(-3).AddDays(1), today),
            "year" => (new DateTime(today.Year, 1, 1), today),
            _ => (From ?? new DateTime(today.Year, 1, 1).AddYears(-1), To ?? today)
        };
        if (from > to) (from, to) = (to, from);
        From = from; To = to;
        D = await _dash.LoadAsync(from, to);
    }
}
