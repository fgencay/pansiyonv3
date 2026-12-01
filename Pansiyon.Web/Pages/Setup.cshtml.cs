using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;

namespace Pansiyon.Web.Pages;

[EnableRateLimiting("authentication")]
public class SetupModel(PansiyonDb db, PasswordHasher<Administrator> hasher) : PageModel
{
    [BindProperty, Required, StringLength(50, MinimumLength = 3)] public string Username { get; set; } = "";
    [BindProperty, Required, StringLength(128, MinimumLength = 12), DataType(DataType.Password)] public string Password { get; set; } = "";
    [BindProperty, Compare(nameof(Password), ErrorMessage = "Parolalar aynı olmalıdır."), DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
    public async Task<IActionResult> OnGetAsync() => await db.Administrators.AnyAsync() ? RedirectToPage("/Login") : Page();
    public async Task<IActionResult> OnPostAsync()
    {
        if (await db.Administrators.AnyAsync()) return RedirectToPage("/Login");
        if (string.IsNullOrWhiteSpace(Username)) ModelState.AddModelError(nameof(Username), "Kullanıcı adı girin.");
        if (!ModelState.IsValid) return Page();
        var admin = new Administrator { Id = 1, Username = Username.Trim() };
        admin.PasswordHash = hasher.HashPassword(admin, Password);
        db.Administrators.Add(admin);
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { return RedirectToPage("/Login"); }
        TempData["Notice"] = "Yönetici hesabınız oluşturuldu. Giriş yapabilirsiniz.";
        return RedirectToPage("/Login");
    }
}
