using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Bookings;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Services
{
    public enum BookingError
    {
        InvalidInput,
        NotFound,
        Conflict,
        DatabaseBusy
    }

    public record CreateBookingResult(BookingDto? Booking, BookingError? Error, string? Message);

    public class BookingService
    {
        private readonly AppDbContext _context;

        public BookingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<BookingDto>> GetAllAsync()
        {
            return await GetBookingDtos()
                .OrderBy(booking => booking.Id)
                .ToListAsync();
        }

        public async Task<BookingDto?> GetByIdAsync(int id)
        {
            return await GetBookingDtos()
                .Where(booking => booking.Id == id)
                .FirstOrDefaultAsync();
        }

        public async Task<CreateBookingResult> CreateAsync(CreateBookingDto dto)
        {
            if (dto.GuestId <= 0 || dto.RoomId <= 0 || dto.NumberOfGuests <= 0)
            {
                return new(null, BookingError.InvalidInput, "A vendég és a szoba azonosítója, valamint a vendégszám legyen pozitív.");
            }

            var dateError = ValidateDates(dto.CheckIn, dto.CheckOut);
            if (dateError != null)
            {
                return dateError;
            }

            var checkIn = dto.CheckIn!.Value;
            var checkOut = dto.CheckOut!.Value;

            try
            {
                // Az SQLite írási tranzakciója már az ütközésvizsgálat előtt kezdődik.
                await using var transaction = await _context.Database.BeginTransactionAsync();

                if (!await _context.Guests.AnyAsync(guest => guest.Id == dto.GuestId))
                {
                    return new(null, BookingError.NotFound, "A megadott vendég nem található.");
                }

                var room = await _context.Rooms
                    .AsNoTracking()
                    .Include(room => room.RoomType)
                    .FirstOrDefaultAsync(room => room.Id == dto.RoomId);

                if (room == null)
                {
                    return new(null, BookingError.NotFound, "A megadott szoba nem található.");
                }

                var roomError = ValidateRoom(room, dto.NumberOfGuests);
                if (roomError != null)
                {
                    return roomError;
                }

                if (await HasOverlapAsync(dto.RoomId, checkIn, checkOut))
                {
                    return new(null, BookingError.Conflict, "A szoba a megadott időszakban már foglalt.");
                }

                var booking = new Booking
                {
                    GuestId = dto.GuestId,
                    RoomId = dto.RoomId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    NumberOfGuests = dto.NumberOfGuests,
                    TotalPrice = CalculateTotalPrice(checkIn, checkOut, room.RoomType.PricePerNight),
                    Status = BookingStatus.Pending,
                    CreatedAt = DateTime.Now
                };

                _context.Bookings.Add(booking);
                await _context.SaveChangesAsync();

                var savedBooking = await GetBookingDtos().SingleAsync(b => b.Id == booking.Id);
                await transaction.CommitAsync();
                return new(savedBooking, null, null);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqliteException { SqliteErrorCode: 5 or 6 })
            {
                // SQLITE_BUSY vagy SQLITE_LOCKED, akár DbUpdateException belsejében is.
                return new(null, BookingError.DatabaseBusy, "Az adatbázis foglalt. Próbáld újra később.");
            }
        }

        private static CreateBookingResult? ValidateDates(DateOnly? checkIn, DateOnly? checkOut)
        {
            if (checkIn == null || checkOut == null)
            {
                return new(null, BookingError.InvalidInput, "Az érkezés és a távozás dátuma kötelező.");
            }

            if (checkOut <= checkIn)
            {
                return new(null, BookingError.InvalidInput, "A távozás dátuma legyen későbbi az érkezésnél.");
            }

            return null;
        }

        private static CreateBookingResult? ValidateRoom(Room room, int numberOfGuests)
        {
            if (!room.IsActive)
            {
                return new(null, BookingError.Conflict, "A szoba inaktív, ezért nem foglalható.");
            }

            if (numberOfGuests > room.RoomType.Capacity)
            {
                return new(null, BookingError.InvalidInput, $"A szobában legfeljebb {room.RoomType.Capacity} vendég fér el.");
            }

            if (room.RoomType.PricePerNight <= 0)
            {
                return new(null, BookingError.Conflict, "A szoba éjszakánkénti ára nem pozitív.");
            }

            return null;
        }

        private async Task<bool> HasOverlapAsync(int roomId, DateOnly checkIn, DateOnly checkOut, int? excludedBookingId = null)
        {
            return await _context.Bookings.AnyAsync(booking =>
                booking.RoomId == roomId &&
                booking.Status != BookingStatus.Cancelled &&
                (excludedBookingId == null || booking.Id != excludedBookingId) &&
                booking.CheckIn < checkOut && booking.CheckOut > checkIn);
        }

        private static decimal CalculateTotalPrice(DateOnly checkIn, DateOnly checkOut, decimal pricePerNight)
        {
            int nights = checkOut.DayNumber - checkIn.DayNumber;
            return nights * pricePerNight;
        }

        private IQueryable<BookingDto> GetBookingDtos()
        {
            return _context.Bookings
                .AsNoTracking()
                .Select(booking => new BookingDto
                {
                    Id = booking.Id,
                    GuestId = booking.GuestId,
                    RoomId = booking.RoomId,
                    CheckIn = booking.CheckIn,
                    CheckOut = booking.CheckOut,
                    NumberOfGuests = booking.NumberOfGuests,
                    Status = booking.Status,
                    TotalPrice = booking.TotalPrice,
                    CreatedAt = booking.CreatedAt
                });
        }
    }
}
