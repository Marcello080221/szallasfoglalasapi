using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Data
{
    public static class BookingDataSeeder
    {
        public static async Task SeedAsync(AppDbContext context)
        {
            await using var transaction = await context.Database.BeginTransactionAsync();

            if (await context.Bookings.AnyAsync() || await context.Reviews.AnyAsync())
            {
                Console.WriteLine("A mintaadatok betöltése kimarad, mert már van foglalás vagy értékelés.");
                return;
            }

            var rooms = await context.Rooms
                .Include(room => room.RoomType)
                .Where(room => room.IsActive && room.RoomType.Capacity > 0
                    && room.RoomType.PricePerNight > 0)
                .OrderBy(room => room.Id)
                .ToListAsync();

            var guests = await context.Guests.OrderBy(guest => guest.Id).ToListAsync();

            if (rooms.Count == 0 || guests.Count == 0)
            {
                throw new InvalidOperationException(
                    "A mintafoglalásokhoz legalább egy vendég és egy aktív, pozitív férőhelyű és éjszakánkénti árú szoba szükséges.");
            }

            var today = DateOnly.FromDateTime(DateTime.Today);
            var bookings = new List<Booking>();

            void AddBooking(BookingStatus status, int startDay, int nights, Room? selectedRoom = null)
            {
                // A rendelkezésre álló szobákat és vendégeket sorban, körbehaladva választjuk ki.
                var room = selectedRoom ?? rooms[bookings.Count % rooms.Count];
                var guest = guests[bookings.Count % guests.Count];
                var checkIn = today.AddDays(startDay);
                var createdOn = checkIn < today ? checkIn.AddDays(-7) : today.AddDays(-1);

                bookings.Add(new Booking
                {
                    GuestId = guest.Id,
                    RoomId = room.Id,
                    CheckIn = checkIn,
                    CheckOut = checkIn.AddDays(nights),
                    NumberOfGuests = Math.Min(2, room.RoomType.Capacity),
                    Status = status,
                    TotalPrice = nights * room.RoomType.PricePerNight,
                    CreatedAt = createdOn.ToDateTime(new TimeOnly(10, 0))
                });
            }

            // Egyetlen aktív szoba esetén sem ütköznek az időszakok.
            AddBooking(BookingStatus.CheckedOut, -30, 3);
            AddBooking(BookingStatus.CheckedOut, -22, 4);
            AddBooking(BookingStatus.CheckedOut, -14, 2);
            AddBooking(BookingStatus.CheckedOut, -8, 3);
            AddBooking(BookingStatus.CheckedIn, -1, 3);
            AddBooking(BookingStatus.Confirmed, 4, 3, rooms[0]);
            AddBooking(BookingStatus.Confirmed, 10, 2);
            AddBooking(BookingStatus.Pending, 15, 4);
            AddBooking(BookingStatus.Pending, 22, 3);

            // A lemondott foglalás szándékosan egybeesik az első visszaigazolttal.
            AddBooking(BookingStatus.Cancelled, 4, 3, rooms[0]);

            context.Bookings.AddRange(bookings);
            await context.SaveChangesAsync();

            var completed = bookings.Where(b => b.Status == BookingStatus.CheckedOut).ToList();

            Review CreateReview(Booking booking, int rating, string? comment)
            {
                return new Review
                {
                    BookingId = booking.Id,
                    Rating = rating,
                    Comment = comment,
                    CreatedAt = booking.CheckOut.ToDateTime(new TimeOnly(18, 0))
                };
            }

            context.Reviews.AddRange(
                CreateReview(completed[0], 5, "Csendes volt a szoba, és a korai induláshoz reggelit is csomagoltak."),
                CreateReview(completed[1], 4, null),
                CreateReview(completed[2], 3, "A szoba tiszta volt, de az utcai zaj miatt nehezen aludtunk el."));

            await context.SaveChangesAsync();
            await transaction.CommitAsync();
        }
    }
}
