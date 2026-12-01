using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;
namespace Pansiyon.Web.Pages.Bookings;
public class EditModel(PansiyonDb db, BookingService bookings) : PageModel
{
    [BindProperty] public BookingInput Input { get; set; } = new();
    public List<Room> Rooms { get; set; } = [];
    public async Task<IActionResult> OnGetAsync(int? id, int? roomId, DateOnly? start, DateOnly? end)
    {
        await LoadRooms();
        if (id is null)
        {
            var room = Rooms.FirstOrDefault(r => r.Id == roomId);
            if (room is not null) { Input.RoomId = room.Id; Input.NightlyRate = room.NightlyRate; }
            if (start.HasValue && end.HasValue && end > start) { Input.CheckIn = start.Value; Input.CheckOut = end.Value; }
            return Page();
        }
        var stay = await db.Stays.AsNoTracking().Include(s => s.Guest).SingleOrDefaultAsync(s => s.Id == id);
        if (stay is null) return NotFound();
        if (stay.Status != StayStatus.Active) return RedirectToPage("Index");
        Input = new BookingInput { Id = stay.Id, Version = stay.Version, FirstName = stay.Guest.FirstName, LastName = stay.Guest.LastName, Gender = stay.Guest.Gender, Phone = stay.Guest.Phone, Email = stay.Guest.Email, IdentityNumber = stay.Guest.IdentityNumber, RoomId = stay.RoomId, CheckIn = stay.CheckIn, CheckOut = stay.CheckOut, NightlyRate = stay.NightlyRate };
        return Page();
    }
    public async Task<IActionResult> OnPostAsync()
    {
        await LoadRooms();
        if (!ModelState.IsValid) return Page();
        var result = await bookings.SaveAsync(Input);
        if (!result.Success) { ModelState.AddModelError("", result.Error); return Page(); }
        TempData["Notice"] = Input.Id == 0 ? "Müşteri ve konaklama birlikte kaydedildi." : "Konaklama güncellendi.";
        return RedirectToPage("Index");
    }
    private async Task LoadRooms() => Rooms = await db.Rooms.AsNoTracking().OrderBy(r => r.Number).ToListAsync();
}
