using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;
namespace Pansiyon.Web.Pages.Bookings;
public class IndexModel(PansiyonDb db, BookingService bookings) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public string Filter { get; set; } = "active";
    public List<Stay> Stays { get; set; } = [];
    public async Task OnGetAsync()
    {
        var query = db.Stays.AsNoTracking().Include(s => s.Guest).Include(s => s.Room).AsQueryable();
        query = Filter switch { "all" => query, "closed" => query.Where(s => s.Status == StayStatus.CheckedOut), "cancelled" => query.Where(s => s.Status == StayStatus.Cancelled), _ => query.Where(s => s.Status == StayStatus.Active) };
        if (!string.IsNullOrWhiteSpace(Search))
        {
            var search = Search.Trim();
            query = query.Where(s => (s.Guest.FirstName + " " + s.Guest.LastName).Contains(search) || s.Guest.Phone.Contains(search) || s.Room.Number.Contains(search));
        }
        Stays = await query.OrderByDescending(s => s.CheckIn).ThenByDescending(s => s.Id).Take(200).ToListAsync();
    }
    public async Task<IActionResult> OnPostCloseAsync(int id, Guid version, bool cancel)
    {
        var success = await bookings.CloseAsync(id, version, cancel);
        TempData["Notice"] = success ? (cancel ? "Konaklama iptal edildi; geçmiş kayıt korundu." : "Çıkış tamamlandı; oda serbest bırakıldı.") : "İşlem yapılamadı. Kayıt değişmiş, kapanmış veya giriş tarihi henüz gelmemiş olabilir.";
        return RedirectToPage(new { Search, Filter });
    }
}
