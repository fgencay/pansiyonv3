using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;
namespace Pansiyon.Web.Pages;
public class FinanceModel(PansiyonDb db) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateOnly Start { get; set; } = new(BusinessDate.Today.Year, BusinessDate.Today.Month, 1);
    [BindProperty(SupportsGet = true)] public DateOnly End { get; set; } = BusinessDate.Today;
    [BindProperty] public ExpenseInput Input { get; set; } = new();
    public List<Expense> Expenses { get; set; } = [];
    public List<Stay> Stays { get; set; } = [];
    public decimal Revenue => Stays.Sum(s => s.Total);
    public decimal ExpenseTotal => Expenses.Sum(e => e.Amount);
    public async Task OnGetAsync() => await Load();
    public async Task<IActionResult> OnPostAsync()
    {
        if (Input.Date.Year < 2000 || Input.Date.Year > 2100) ModelState.AddModelError("Input.Date", "Geçerli bir gider tarihi girin.");
        if (!ModelState.IsValid) { await Load(); return Page(); }
        db.Expenses.Add(new Expense { Category = Input.Category, Amount = Input.Amount, Date = Input.Date, Description = Input.Description.Trim() });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Gider kaydedildi.";
        return RedirectToPage(new { Start = Input.Date.ToString("yyyy-MM-dd"), End = Input.Date.ToString("yyyy-MM-dd") });
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var expense = await db.Expenses.FindAsync(id);
        if (expense is not null) { db.Expenses.Remove(expense); await db.SaveChangesAsync(); }
        TempData["Notice"] = "Gider kaydı kaldırıldı.";
        return RedirectToPage(new { Start = Start.ToString("yyyy-MM-dd"), End = End.ToString("yyyy-MM-dd") });
    }
    private async Task Load()
    {
        if (End < Start) { ModelState.AddModelError("", "Bitiş tarihi başlangıçtan önce olamaz."); return; }
        Expenses = await db.Expenses.AsNoTracking().Where(e => e.Date >= Start && e.Date <= End).OrderByDescending(e => e.Date).ThenByDescending(e => e.Id).ToListAsync();
        Stays = await db.Stays.AsNoTracking().Include(s => s.Guest).Include(s => s.Room).Where(s => s.Status != StayStatus.Cancelled && s.CheckOut >= Start && s.CheckOut <= End).OrderBy(s => s.CheckOut).ToListAsync();
    }
}
