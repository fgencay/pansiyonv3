using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;
namespace Pansiyon.Web.Pages;
public class RoomsModel(PansiyonDb db) : PageModel
{
    [BindProperty(SupportsGet = true)] public DateOnly Start { get; set; } = BusinessDate.Today;
    [BindProperty(SupportsGet = true)] public DateOnly End { get; set; } = BusinessDate.Today.AddDays(1);
    public List<Room> Rooms { get; set; } = [];
    public List<Stay> Conflicts { get; set; } = [];
    public async Task OnGetAsync()
    {
        if (End <= Start) ModelState.AddModelError("", "Çıkış tarihi girişten sonra olmalıdır.");
        Rooms = await db.Rooms.AsNoTracking().OrderBy(r => r.Number).ToListAsync();
        if (!ModelState.IsValid) return;
        Conflicts = await db.Stays.AsNoTracking().Include(s => s.Guest).Where(s => s.Status == StayStatus.Active && s.CheckIn < End && s.CheckOut > Start).ToListAsync();
    }
}
