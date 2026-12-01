using Microsoft.EntityFrameworkCore;

namespace Pansiyon.Web.Data;

public class Administrator
{
    public int Id { get; set; } = 1;
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public int FailedAttempts { get; set; }
    public DateTime? LockedUntilUtc { get; set; }
}

public class Room
{
    public int Id { get; set; }
    public string Number { get; set; } = "";
    public int Capacity { get; set; } = 2;
    public decimal NightlyRate { get; set; } = 1500;
}

public class Guest
{
    public int Id { get; set; }
    public string FirstName { get; set; } = "";
    public string LastName { get; set; } = "";
    public string Gender { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Email { get; set; } = "";
    public string IdentityNumber { get; set; } = "";
    public string FullName => $"{FirstName} {LastName}";
}

public enum StayStatus { Active, CheckedOut, Cancelled }
public class Stay
{
    public int Id { get; set; }
    public int GuestId { get; set; }
    public Guest Guest { get; set; } = null!;
    public int RoomId { get; set; }
    public Room Room { get; set; } = null!;
    public DateOnly CheckIn { get; set; }
    public DateOnly CheckOut { get; set; }
    public decimal NightlyRate { get; set; }
    public StayStatus Status { get; set; }
    public Guid Version { get; set; } = Guid.NewGuid();
    public int Nights => CheckOut.DayNumber - CheckIn.DayNumber;
    public decimal Total => Nights * NightlyRate;
}

public enum ExpenseCategory { Food, Beverage, Snacks, Electricity, Water, Internet, Salary, Other }
public class Expense
{
    public int Id { get; set; }
    public ExpenseCategory Category { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string Description { get; set; } = "";
}

public class GuestMessage
{
    public int Id { get; set; }
    public string Sender { get; set; } = "";
    public string Text { get; set; } = "";
    public DateTime CreatedUtc { get; set; }
}

public class PansiyonDb(DbContextOptions<PansiyonDb> options) : DbContext(options)
{
    public DbSet<Administrator> Administrators => Set<Administrator>();
    public DbSet<Room> Rooms => Set<Room>();
    public DbSet<Guest> Guests => Set<Guest>();
    public DbSet<Stay> Stays => Set<Stay>();
    public DbSet<Expense> Expenses => Set<Expense>();
    public DbSet<GuestMessage> Messages => Set<GuestMessage>();
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Room>().HasIndex(r => r.Number).IsUnique();
        model.Entity<Stay>().Property(s => s.Version).IsConcurrencyToken();
        model.Entity<Stay>().HasIndex(s => new { s.RoomId, s.CheckIn, s.CheckOut });
        model.Entity<Stay>().HasOne(s => s.Room).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Stay>().HasOne(s => s.Guest).WithMany().OnDelete(DeleteBehavior.Restrict);
        model.Entity<Room>().HasData(Enumerable.Range(101, 9).Select(n => new Room { Id = n, Number = n.ToString(), Capacity = 2, NightlyRate = 1500 }));
    }
}
