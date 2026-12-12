using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Bookings;

namespace SzallasfoglalasAPI.Services
{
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
