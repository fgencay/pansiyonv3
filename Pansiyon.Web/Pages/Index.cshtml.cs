using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;
namespace Pansiyon.Web.Pages;
public class IndexModel(PansiyonDb db) : PageModel
{
    public int RoomCount { get; set; }
    public int Occupied { get; set; }
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public decimal MonthRevenue { get; set; }
    public decimal MonthExpenses { get; set; }
    public List<Stay> Current { get; set; } = [];
    public List<Room> Rooms { get; set; } = [];
    public async Task OnGetAsync()
    {
        var today = BusinessDate.Today;
        var month = new DateOnly(today.Year, today.Month, 1);
        Rooms = await db.Rooms.AsNoTracking().OrderBy(r => r.Number).ToListAsync();
        RoomCount = Rooms.Count;
        var stays = await db.Stays.AsNoTracking().Include(s => s.Guest).Include(s => s.Room).Where(s => s.Status != StayStatus.Cancelled).ToListAsync();
        Current = stays.Where(s => s.Status == StayStatus.Active && s.CheckIn <= today && s.CheckOut > today).OrderBy(s => s.Room.Number).ToList();
        Occupied = Current.Select(s => s.RoomId).Distinct().Count();
        Arrivals = stays.Count(s => s.Status == StayStatus.Active && s.CheckIn == today);
        Departures = stays.Count(s => s.Status == StayStatus.Active && s.CheckOut == today);
        MonthRevenue = stays.Where(s => s.CheckOut >= month && s.CheckOut < month.AddMonths(1)).Sum(s => s.Total);
        MonthExpenses = (await db.Expenses.AsNoTracking().Where(e => e.Date >= month && e.Date < month.AddMonths(1)).ToListAsync()).Sum(e => e.Amount);
    }
}
