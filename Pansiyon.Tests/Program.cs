using Microsoft.AspNetCore.Identity;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pansiyon.Web.Data;
using Pansiyon.Web.Services;

// Real SQLite integration checks, without an external database or test framework.
var directory = Path.Combine(Path.GetTempPath(), "pansiyon-tests-" + Guid.NewGuid());
Directory.CreateDirectory(directory);
var path = Path.Combine(directory, "test.db");
var options = new DbContextOptionsBuilder<PansiyonDb>().UseSqlite($"Data Source={path};Default Timeout=30").Options;
var assertions = 0;
void Check(bool condition, string name)
{
    if (!condition) throw new InvalidOperationException("FAILED: " + name);
    assertions++;
    Console.WriteLine("PASS: " + name);
}
BookingInput Input(int room, DateOnly start, DateOnly end) => new()
{
    FirstName = "O'Neil", LastName = "Örnek", Phone = "05321234567", IdentityNumber = "12345678901",
    RoomId = room, CheckIn = start, CheckOut = end, NightlyRate = 1500.50m
};
try
{
    await using (var db = new PansiyonDb(options))
    {
        await db.Database.MigrateAsync();
        Check(await db.Rooms.CountAsync() == 9, "Migration seeds nine rooms");
        Check(!await db.Administrators.AnyAsync(), "No hard-coded administrator");
        var service = new BookingService(db);
        var today = BusinessDate.Today;
        var first = Input(101, today, today.AddDays(3));
        Check((await service.SaveAsync(first)).Success, "Customer and stay save together with apostrophe");
        Check(await db.Guests.CountAsync() == 1 && await db.Stays.CountAsync() == 1, "Exactly one customer and stay saved");
        var saved = await db.Stays.SingleAsync();
        Check(saved.Total == 4501.50m, "Decimal money and night count remain exact");
        Check(!(await service.SaveAsync(Input(101, today.AddDays(1), today.AddDays(4)))).Success, "Overlapping room rejected");
        Check(await db.Guests.CountAsync() == 1, "Rejected booking creates no orphan customer");
        Check((await service.SaveAsync(Input(101, today.AddDays(3), today.AddDays(4)))).Success, "Adjacent checkout/checkin dates accepted");
        Check(!(await service.SaveAsync(Input(102, today, today))).Success, "Zero-night stay rejected");
        Check(!(await service.SaveAsync(Input(102, today, today.AddDays(-1)))).Success, "Reversed dates rejected");
        Check(!(await service.SaveAsync(Input(999, today, today.AddDays(1)))).Success, "Unknown room rejected");
        var invalid = Input(102, today, today.AddDays(1)); invalid.NightlyRate = -1;
        Check(!(await service.SaveAsync(invalid)).Success, "Negative price rejected");
        invalid.NightlyRate = 1.234m;
        Check(!(await service.SaveAsync(invalid)).Success, "Sub-cent price rejected");
        var edit = Input(102, today, today.AddDays(3)); edit.Id = saved.Id; edit.Version = saved.Version;
        Check((await service.SaveAsync(edit)).Success, "Room change saved atomically");
        Check(!(await service.SaveAsync(edit)).Success, "Stale edit rejected");
        Check((await service.SaveAsync(Input(101, today, today.AddDays(2)))).Success, "Previous room released after move");
        Check(!(await service.SaveAsync(Input(102, today, today.AddDays(1)))).Success, "New room is occupied after move");
        await db.Entry(saved).ReloadAsync();
        Check(await service.CloseAsync(saved.Id, saved.Version, false), "Same-day checkout succeeds");
        Check(saved.Status == StayStatus.CheckedOut && saved.Nights == 1, "Early departure updates charge to minimum one night");
        Check(!await service.CloseAsync(saved.Id, saved.Version, false), "Repeated checkout rejected");
        Check((await service.SaveAsync(Input(102, today, today.AddDays(1)))).Success, "Checkout releases room");
        var current = await db.Stays.OrderByDescending(s => s.Id).FirstAsync();
        Check(await service.CloseAsync(current.Id, current.Version, true), "Cancellation succeeds");
        Check(await db.Stays.AnyAsync(s => s.Id == current.Id && s.Status == StayStatus.Cancelled), "Cancellation preserves history");
        Check((await service.SaveAsync(Input(103, today.AddDays(10), today.AddDays(11)))).Success, "Future reservation accepted");
        var future = await db.Stays.OrderByDescending(s => s.Id).FirstAsync();
        Check(!await service.CloseAsync(future.Id, future.Version, false), "Checkout before arrival rejected");
        var hasher = new PasswordHasher<Administrator>();
        var admin = new Administrator { Username = "manager" };
        admin.PasswordHash = hasher.HashPassword(admin, "a-strong-test-password");
        Check(admin.PasswordHash != "a-strong-test-password" && hasher.VerifyHashedPassword(admin, admin.PasswordHash, "a-strong-test-password") != PasswordVerificationResult.Failed, "Password is salted and verifiable");
        db.Expenses.Add(new Expense { Amount = 40000.75m, Category = ExpenseCategory.Internet, Date = today, Description = "Large internet bill" });
        await db.SaveChangesAsync();
    }
    // Independent contexts/connections exercise the actual cross-request writer lock.
    var start = BusinessDate.Today.AddDays(20);
    var results = await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => Task.Run(async () =>
    {
        await using var db = new PansiyonDb(options);
        return await new BookingService(db).SaveAsync(Input(109, start, start.AddDays(2)));
    })));
    Check(results.Count(r => r.Success) == 1, "Concurrent overlapping bookings allow exactly one writer");
    await using (var reopened = new PansiyonDb(options))
    {
        Check(await reopened.Stays.CountAsync(s => s.RoomId == 109) == 1, "Concurrent write persists exactly once");
        Check((await reopened.Expenses.ToListAsync()).Sum(e => e.Amount) == 40000.75m, "Large decimal expense survives database reopen");
        Check((await reopened.Messages.ToListAsync()).Count == 0, "Empty collections remain safe");
    }
    Console.WriteLine($"All {assertions} integration checks passed.");
}
finally
{
    SqliteConnection.ClearAllPools();
    Directory.Delete(directory, recursive: true);
}
