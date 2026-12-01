using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;

namespace Pansiyon.Web.Pages;

[EnableRateLimiting("authentication")]
public class LoginModel(PansiyonDb db, PasswordHasher<Administrator> hasher, TimeProvider time) : PageModel
{
    [BindProperty, Required, StringLength(50)] public string Username { get; set; } = "";
    [BindProperty, Required, StringLength(128), DataType(DataType.Password)] public string Password { get; set; } = "";
    public async Task<IActionResult> OnGetAsync()
    {
        if (!await db.Administrators.AnyAsync()) return RedirectToPage("/Setup");
        return User.Identity?.IsAuthenticated == true ? RedirectToPage("/Index") : Page();
    }
    public async Task<IActionResult> OnPostAsync(string? returnUrl)
    {
        if (!ModelState.IsValid) return Page();
        // Serialize failed-attempt updates as well as successful logins.
        await db.Database.OpenConnectionAsync();
        await using var tx = ((Microsoft.Data.Sqlite.SqliteConnection)db.Database.GetDbConnection()).BeginTransaction(deferred: false);
        await using var enlisted = await db.Database.UseTransactionAsync(tx);
        var admin = await db.Administrators.SingleOrDefaultAsync(a => a.Id == 1);
        if (admin is null) return RedirectToPage("/Setup");
        var now = time.GetUtcNow().UtcDateTime;
        var result = hasher.VerifyHashedPassword(admin, admin.PasswordHash, Password);
        if (admin.LockedUntilUtc > now || !string.Equals(admin.Username, Username.Trim(), StringComparison.OrdinalIgnoreCase)
            || result == PasswordVerificationResult.Failed)
        {
            if (!(admin.LockedUntilUtc > now))
            {
                admin.FailedAttempts++;
                if (admin.FailedAttempts >= 5) { admin.LockedUntilUtc = now.AddMinutes(15); admin.FailedAttempts = 0; }
                await db.SaveChangesAsync();
                await tx.CommitAsync();
            }
            ModelState.AddModelError("", "Giriş başarısız. Bilgilerinizi kontrol edin; art arda hatalı girişlerde 15 dakika bekleyin.");
            return Page();
        }
        admin.FailedAttempts = 0;
        admin.LockedUntilUtc = null;
        if (result == PasswordVerificationResult.SuccessRehashNeeded) admin.PasswordHash = hasher.HashPassword(admin, Password);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "1"), new Claim(ClaimTypes.Name, admin.Username)], CookieAuthenticationDefaults.AuthenticationScheme)));
        return Url.IsLocalUrl(returnUrl) ? LocalRedirect(returnUrl!) : RedirectToPage("/Index");
    }
}
