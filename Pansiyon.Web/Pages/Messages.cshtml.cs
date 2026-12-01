using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
namespace Pansiyon.Web.Pages;
public class MessagesModel(PansiyonDb db, TimeProvider time) : PageModel
{
    [BindProperty, Required(ErrorMessage = "Ad soyad girin."), StringLength(160)] public string Sender { get; set; } = "";
    [BindProperty, Required(ErrorMessage = "Mesaj girin."), StringLength(4000)] public string Text { get; set; } = "";
    public List<GuestMessage> Messages { get; set; } = [];
    public async Task OnGetAsync() => await Load();
    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid) { await Load(); return Page(); }
        db.Messages.Add(new GuestMessage { Sender = Sender.Trim(), Text = Text.Trim(), CreatedUtc = time.GetUtcNow().UtcDateTime });
        await db.SaveChangesAsync();
        TempData["Notice"] = "Müşteri mesajı kaydedildi.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        var message = await db.Messages.FindAsync(id);
        if (message is not null) { db.Messages.Remove(message); await db.SaveChangesAsync(); }
        TempData["Notice"] = "Mesaj silindi.";
        return RedirectToPage();
    }
    private async Task Load() => Messages = await db.Messages.AsNoTracking().OrderByDescending(m => m.CreatedUtc).Take(100).ToListAsync();
}
