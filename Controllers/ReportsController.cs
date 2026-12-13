using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.Models;
using SzallasfoglalasAPI.DTOs.Reports;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("occupancy")]
        public async Task<IActionResult> GetOccupancy(DateOnly? date)
        {
            var day = date ?? DateOnly.FromDateTime(DateTime.Today);

            var occupiedRooms = _context.Bookings
                .Where(b => b.Status != BookingStatus.Cancelled
                    && b.CheckIn <= day
                    && b.CheckOut > day)
                .Select(b => b.RoomId);

            var result = await _context.RoomTypes
                .Select(t => new OccupancyDto
                {
                    RoomTypeName = t.Name,

                    TotalRooms = _context.Rooms.Count(r =>
                        r.RoomTypeId == t.Id && r.IsActive),

                    OccupiedRooms = _context.Rooms.Count(r =>
                        r.RoomTypeId == t.Id && r.IsActive
                        && occupiedRooms.Contains(r.Id))
                })
                .ToListAsync();

            foreach (var item in result)
            {
                item.OccupancyPercent = item.TotalRooms == 0
                    ? 0
                    : Math.Round(
                        item.OccupiedRooms * 100.0 / item.TotalRooms, 2);
            }

            return Ok(result);
        }

        [HttpGet("revenue")]
        public async Task<IActionResult> GetRevenue(DateOnly from, DateOnly to)
        {
            if (from >= to)
                return BadRequest("Hibas idoszak.");

            var query = _context.Bookings
                .Where(b => b.Status == BookingStatus.CheckedOut
                    && b.CheckOut >= from
                    && b.CheckOut < to);

            var result = new RevenueDto
            {
                From = from,
                To = to,
                BookingCount = await query.CountAsync(),
                TotalRevenue = await query.SumAsync(b => b.TotalPrice)
            };

            return Ok(result);
        }

        [HttpGet("ratings")]
        public async Task<IActionResult> GetRatings()
        {
            var result = await _context.Rooms
                .OrderBy(r => r.Number)
                .Select(r => new RoomRatingDto
                {
                    RoomId = r.Id,
                    RoomNumber = r.Number,
                    ReviewCount = _context.Reviews
                        .Count(x => x.Booking.RoomId == r.Id),
                    AverageRating = _context.Reviews
                        .Where(x => x.Booking.RoomId == r.Id)
                        .Average(x => (double?)x.Rating)
                })
                .ToListAsync();

            return Ok(result);
        }

        [HttpGet("top-guests")]
        public async Task<IActionResult> GetTopGuests(int limit = 10)
        {
            if (limit < 1 || limit > 100)
                return BadRequest("Hibas darabszam.");

            var result = await _context.Bookings
                .Where(b => b.Status != BookingStatus.Cancelled)
                .GroupBy(b => new { b.GuestId, b.Guest.Name })
                .Select(g => new GuestBookingDto
                {
                    GuestId = g.Key.GuestId,
                    GuestName = g.Key.Name,
                    BookingCount = g.Count()
                })
                .OrderByDescending(g => g.BookingCount)
                .ThenBy(g => g.GuestId)
                .Take(limit)
                .ToListAsync();

            return Ok(result);
        }
    }
}



