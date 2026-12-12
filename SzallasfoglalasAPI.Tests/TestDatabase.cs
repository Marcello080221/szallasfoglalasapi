using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Tests;

// Az xUnit minden tesztesethez új példányt és külön kapcsolatot kap.
public abstract class TestDatabase : IAsyncLifetime
{
    private readonly SqliteConnection connection = new("Data Source=:memory:");
    protected AppDbContext Db { get; private set; } = null!;
    protected DateOnly Today { get; } = DateOnly.FromDateTime(DateTime.Today);
    protected Room Active { get; } = new()
    {
        Number = "A", IsActive = true,
        RoomType = new RoomType { Name = "Double", Capacity = 2, PricePerNight = 12000.50m }
    };
    protected Room Single { get; } = new()
    {
        Number = "B", IsActive = true,
        RoomType = new RoomType { Name = "Single", Capacity = 1, PricePerNight = 9000m }
    };
    protected Room Inactive { get; } = new() { Number = "C", IsActive = false };
    protected Guest[] Guests { get; } = Enumerable.Range(1, 5)
        .Select(i => new Guest { Name = $"Guest {i}", Email = $"guest{i}@example.com" }).ToArray();

    public async Task InitializeAsync()
    {
        await connection.OpenAsync();
        Db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await Db.Database.EnsureCreatedAsync();

        Inactive.RoomType = Active.RoomType;
        Db.Rooms.AddRange(Active, Single, Inactive);
        Db.Guests.AddRange(Guests);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
    }

    protected async Task<Booking> AddBooking(BookingStatus status, int start = 10, int nights = 2,
        Guest? guest = null, Room? room = null)
    {
        room ??= Active;
        var booking = new Booking
        {
            GuestId = (guest ?? Guests[0]).Id,
            RoomId = room.Id,
            CheckIn = Today.AddDays(start),
            CheckOut = Today.AddDays(start + nights),
            Status = status,
            NumberOfGuests = 1,
            TotalPrice = nights * room.RoomType.PricePerNight,
            CreatedAt = Today.AddDays(Math.Min(start, 0) - 1).ToDateTime(TimeOnly.MinValue)
        };
        Db.Bookings.Add(booking);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return booking;
    }

    public async Task DisposeAsync()
    {
        try
        {
            await Db.DisposeAsync();
        }
        finally
        {
            await connection.DisposeAsync();
        }
    }
}
