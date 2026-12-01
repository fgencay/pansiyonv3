using System.ComponentModel.DataAnnotations;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;

namespace Pansiyon.Web.Services;

public class BookingInput : IValidatableObject
{
    public int Id { get; set; }
    public Guid Version { get; set; }
    [Required(ErrorMessage = "Ad zorunludur."), StringLength(80)]
    public string FirstName { get; set; } = "";
    [Required(ErrorMessage = "Soyad zorunludur."), StringLength(80)]
    public string LastName { get; set; } = "";
    [StringLength(30)] public string? Gender { get; set; }
    [Required(ErrorMessage = "Telefon zorunludur."), RegularExpression(@"\+?[0-9 ()-]{10,20}", ErrorMessage = "Geçerli bir telefon girin.")]
    public string Phone { get; set; } = "";
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta girin."), StringLength(150)] public string? Email { get; set; }
    [Required, RegularExpression(@"[0-9]{11}", ErrorMessage = "TC kimlik numarası 11 rakam olmalıdır.")]
    public string IdentityNumber { get; set; } = "";
    [Range(101, 109, ErrorMessage = "Bir oda seçin.")] public int RoomId { get; set; }
    [DataType(DataType.Date)] public DateOnly CheckIn { get; set; } = BusinessDate.Today;
    [DataType(DataType.Date)] public DateOnly CheckOut { get; set; } = BusinessDate.Today.AddDays(1);
    [Range(typeof(decimal), "0.01", "1000000", ParseLimitsInInvariantCulture = true, ErrorMessage = "Gecelik ücret 0 ile 1.000.000 arasında olmalıdır.")]
    public decimal NightlyRate { get; set; } = 1500;
    public IEnumerable<ValidationResult> Validate(ValidationContext context)
    {
        if (CheckOut <= CheckIn) yield return new("Çıkış tarihi giriş tarihinden sonra olmalıdır.", [nameof(CheckOut)]);
        if (CheckIn.Year < 2000 || CheckOut.Year > 2100) yield return new("Tarih aralığı 2000–2100 arasında olmalıdır.");
        if (CheckOut.DayNumber - CheckIn.DayNumber > 365) yield return new("Konaklama en fazla 365 gece olabilir.");
        if (decimal.Round(NightlyRate, 2) != NightlyRate) yield return new("Ücret en fazla iki ondalık basamak içerebilir.", [nameof(NightlyRate)]);
    }
}

public static class BusinessDate
{
    public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTime.UtcNow, "Europe/Istanbul"));
}

public class BookingService(PansiyonDb db)
{
    // A non-deferred SQLite transaction takes the writer lock before checking availability.
    // This prevents two requests/processes from booking the same room concurrently.
    public async Task<(bool Success, string Error)> SaveAsync(BookingInput input)
    {
        var errors = new List<ValidationResult>();
        if (!Validator.TryValidateObject(input, new ValidationContext(input), errors, true))
            return (false, string.Join(" ", errors.Select(e => e.ErrorMessage)));
        await db.Database.OpenConnectionAsync();
        await using var transaction = ((SqliteConnection)db.Database.GetDbConnection()).BeginTransaction(deferred: false);
        await using var enlisted = await db.Database.UseTransactionAsync(transaction);
        if (!await db.Rooms.AnyAsync(r => r.Id == input.RoomId)) return (false, "Oda bulunamadı.");
        var stay = input.Id == 0 ? null : await db.Stays.Include(s => s.Guest).SingleOrDefaultAsync(s => s.Id == input.Id);
        if (input.Id != 0 && (stay is null || stay.Version != input.Version || stay.Status != StayStatus.Active))
            return (false, "Kayıt değişmiş veya kapanmış. Listeyi yenileyin.");
        if (await db.Stays.AnyAsync(s => s.Id != input.Id && s.RoomId == input.RoomId && s.Status == StayStatus.Active
            && s.CheckIn < input.CheckOut && s.CheckOut > input.CheckIn))
            return (false, "Bu oda seçilen tarihlerde dolu. Başka bir oda veya tarih seçin.");
        if (stay is null)
        {
            stay = new Stay { Guest = new Guest() };
            db.Stays.Add(stay);
        }
        stay.Guest.FirstName = input.FirstName.Trim();
        stay.Guest.LastName = input.LastName.Trim();
        stay.Guest.Gender = input.Gender?.Trim() ?? "";
        stay.Guest.Phone = input.Phone.Trim();
        stay.Guest.Email = input.Email?.Trim() ?? "";
        stay.Guest.IdentityNumber = input.IdentityNumber;
        stay.RoomId = input.RoomId;
        stay.CheckIn = input.CheckIn;
        stay.CheckOut = input.CheckOut;
        stay.NightlyRate = input.NightlyRate;
        stay.Version = Guid.NewGuid();
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return (true, "");
    }

    public async Task<bool> CloseAsync(int id, Guid version, bool cancel)
    {
        var stay = await db.Stays.SingleOrDefaultAsync(s => s.Id == id);
        if (stay is null || stay.Version != version || stay.Status != StayStatus.Active) return false;
        if (!cancel)
        {
            var today = BusinessDate.Today;
            if (today < stay.CheckIn) return false;
            // Retain at least one night's charge for same-day departures.
            if (today < stay.CheckOut) stay.CheckOut = today <= stay.CheckIn ? stay.CheckIn.AddDays(1) : today;
        }
        stay.Status = cancel ? StayStatus.Cancelled : StayStatus.CheckedOut;
        stay.Version = Guid.NewGuid();
        try { await db.SaveChangesAsync(); return true; }
        catch (DbUpdateConcurrencyException) { return false; }
    }
}
