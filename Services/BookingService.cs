using System.Linq.Expressions;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Bookings;
using SzallasfoglalasAPI.DTOs.Common;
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

    public record BookingResult(BookingDto? Booking, BookingError? Error, string? Message);

    public class BookingService
    {
        private readonly AppDbContext _context;

        public BookingService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResultDto<BookingDto>> GetAllAsync(BookingQueryDto query)
        {
            var bookings = GetBookingDtos();

            if (query.GuestId.HasValue)
            {
                bookings = bookings.Where(b => b.GuestId == query.GuestId.Value);
            }

            if (query.Status.HasValue)
            {
                bookings = bookings.Where(b => b.Status == query.Status.Value);
            }

            if (query.From.HasValue)
            {
                bookings = bookings.Where(b => b.CheckOut > query.From.Value);
            }

            if (query.To.HasValue)
            {
                bookings = bookings.Where(b => b.CheckIn < query.To.Value);
            }

            var totalCount = await bookings.CountAsync();
            var skip = checked((query.Page - 1) * query.PageSize);
            var items = await SortBookings(bookings, query)
                .Skip(skip)
                .Take(query.PageSize)
                .ToListAsync();

            return new PagedResultDto<BookingDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
            };
        }

        private static IOrderedQueryable<BookingDto> SortBookings(IQueryable<BookingDto> bookings, BookingQueryDto query)
        {
            IOrderedQueryable<BookingDto> SortBy<TKey>(Expression<Func<BookingDto, TKey>> key)
            {
                return query.SortDescending ? bookings.OrderByDescending(key) : bookings.OrderBy(key);
            }

            var sorted = query.SortBy.ToLowerInvariant() switch
            {
                "id" => SortBy(b => b.Id),
                "checkin" => SortBy(b => b.CheckIn),
                "checkout" => SortBy(b => b.CheckOut),
                "createdat" => SortBy(b => b.CreatedAt),
                "numberofguests" => SortBy(b => b.NumberOfGuests),
                "status" => SortBy(b => b.Status),
                // SQLite-ban a double konverzió miatt nagyon közeli decimal árak azonosnak tűnhetnek.
                "totalprice" => SortBy(b => (double)b.TotalPrice),
                _ => throw new ArgumentException("Ismeretlen rendezési mező.", nameof(query.SortBy))
            };

            return sorted.ThenBy(b => b.Id);
        }

        public async Task<BookingDto?> GetByIdAsync(int id)
        {
            return await GetBookingDtos()
                .Where(booking => booking.Id == id)
                .FirstOrDefaultAsync();
        }

        public async Task<BookingResult> CreateAsync(CreateBookingDto dto)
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

                var (room, error) = await CheckAvailabilityAsync(dto.RoomId, dto.NumberOfGuests, checkIn, checkOut);
                if (error != null)
                {
                    return error;
                }

                var booking = new Booking
                {
                    GuestId = dto.GuestId,
                    RoomId = dto.RoomId,
                    CheckIn = checkIn,
                    CheckOut = checkOut,
                    NumberOfGuests = dto.NumberOfGuests,
                    TotalPrice = CalculateTotalPrice(checkIn, checkOut, room!.RoomType.PricePerNight),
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

        public async Task<BookingResult> UpdateAsync(int id, UpdateBookingDto dto)
        {
            if (id <= 0 || dto.RoomId <= 0 || dto.NumberOfGuests <= 0)
            {
                return new(null, BookingError.InvalidInput, "A foglalás és a szoba azonosítója, valamint a vendégszám legyen pozitív.");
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

                var booking = await _context.Bookings.AsTracking().FirstOrDefaultAsync(b => b.Id == id);
                if (booking == null)
                {
                    return new(null, BookingError.NotFound, "A megadott azonosítóval nem található foglalás.");
                }

                if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed)
                {
                    return new(null, BookingError.Conflict, "Csak függőben lévő vagy megerősített foglalás módosítható.");
                }

                var (room, error) = await CheckAvailabilityAsync(
                    dto.RoomId, dto.NumberOfGuests, checkIn, checkOut, excludedBookingId: id);
                if (error != null)
                {
                    return error;
                }

                if (booking.RoomId != dto.RoomId || booking.CheckIn != checkIn || booking.CheckOut != checkOut)
                {
                    booking.TotalPrice = CalculateTotalPrice(checkIn, checkOut, room!.RoomType.PricePerNight);
                }

                booking.RoomId = dto.RoomId;
                booking.CheckIn = checkIn;
                booking.CheckOut = checkOut;
                booking.NumberOfGuests = dto.NumberOfGuests;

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

        public async Task<BookingResult> UpdateStatusAsync(int id, UpdateBookingStatusDto dto)
        {
            if (id <= 0)
            {
                return new(null, BookingError.InvalidInput, "A foglalás azonosítója legyen pozitív.");
            }

            if (dto.Status == null || !Enum.IsDefined(dto.Status.Value))
            {
                return new(null, BookingError.InvalidInput, "Érvényes foglalási állapot megadása kötelező.");
            }

            var newStatus = dto.Status.Value;
            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var booking = await _context.Bookings.AsTracking().FirstOrDefaultAsync(b => b.Id == id);
                if (booking == null)
                {
                    return new(null, BookingError.NotFound, "A megadott azonosítóval nem található foglalás.");
                }

                if (booking.Status != newStatus)
                {
                    if (!IsValidStatusTransition(booking.Status, newStatus))
                    {
                        return new(null, BookingError.Conflict,
                            $"A foglalás {booking.Status} állapotból nem állítható {newStatus} állapotba.");
                    }

                    booking.Status = newStatus;
                    await _context.SaveChangesAsync();
                }

                var savedBooking = await GetBookingDtos().SingleAsync(b => b.Id == id);
                await transaction.CommitAsync();
                return new(savedBooking, null, null);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqliteException { SqliteErrorCode: 5 or 6 })
            {
                return new(null, BookingError.DatabaseBusy, "Az adatbázis foglalt. Próbáld újra később.");
            }
        }

        public async Task<BookingResult> CancelAsync(int id)
        {
            if (id <= 0)
            {
                return new(null, BookingError.InvalidInput, "A foglalás azonosítója legyen pozitív.");
            }

            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var booking = await _context.Bookings.AsTracking().FirstOrDefaultAsync(b => b.Id == id);
                if (booking == null)
                {
                    return new(null, BookingError.NotFound, "A megadott azonosítóval nem található foglalás.");
                }

                if (booking.Status != BookingStatus.Cancelled)
                {
                    if (booking.Status != BookingStatus.Pending && booking.Status != BookingStatus.Confirmed)
                    {
                        return new(null, BookingError.Conflict, "Csak függőben lévő vagy megerősített foglalás mondható le.");
                    }

                    var today = DateOnly.FromDateTime(DateTime.Today);
                    if (today >= booking.CheckIn)
                    {
                        return new(null, BookingError.Conflict, "A foglalás csak az érkezés napja előtt mondható le.");
                    }

                    booking.Status = BookingStatus.Cancelled;
                    await _context.SaveChangesAsync();
                }

                var savedBooking = await GetBookingDtos().SingleAsync(b => b.Id == id);
                await transaction.CommitAsync();
                return new(savedBooking, null, null);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqliteException { SqliteErrorCode: 5 or 6 })
            {
                return new(null, BookingError.DatabaseBusy, "Az adatbázis foglalt. Próbáld újra később.");
            }
        }

        private static bool IsValidStatusTransition(BookingStatus current, BookingStatus next)
        {
            return (current == BookingStatus.Pending && next == BookingStatus.Confirmed)
                || (current == BookingStatus.Confirmed && next == BookingStatus.CheckedIn)
                || (current == BookingStatus.CheckedIn && next == BookingStatus.CheckedOut);
        }

        private async Task<(Room? Room, BookingResult? Error)> CheckAvailabilityAsync(
            int roomId, int numberOfGuests, DateOnly checkIn, DateOnly checkOut, int? excludedBookingId = null)
        {
            var room = await _context.Rooms
                .AsNoTracking()
                .Include(room => room.RoomType)
                .FirstOrDefaultAsync(room => room.Id == roomId);

            if (room == null)
            {
                return (null, new BookingResult(null, BookingError.NotFound, "A megadott szoba nem található."));
            }

            var roomError = ValidateRoom(room, numberOfGuests);
            if (roomError != null)
            {
                return (null, roomError);
            }

            if (await HasOverlapAsync(roomId, checkIn, checkOut, excludedBookingId))
            {
                return (null, new BookingResult(null, BookingError.Conflict, "A szoba a megadott időszakban már foglalt."));
            }

            return (room, null);
        }

        private static BookingResult? ValidateDates(DateOnly? checkIn, DateOnly? checkOut)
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

        private static BookingResult? ValidateRoom(Room room, int numberOfGuests)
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
