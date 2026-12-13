using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Rooms;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/rooms")]
    public class AvailableRoomsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public AvailableRoomsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet("available")]
        public async Task<IActionResult> GetAvailable(
            DateOnly? checkIn,
            DateOnly? checkOut,
            int numberOfGuests = 1,
            int page = 1,
            int pageSize = 10,
            string sortBy = "price",
            bool sortDescending = false)
        {
            if (!checkIn.HasValue || !checkOut.HasValue)
                return BadRequest("A datumok megadasa kotelezo.");

            if (checkOut.Value <= checkIn.Value)
                return BadRequest("Hibas datumok.");

            if (numberOfGuests < 1 || numberOfGuests > 10)
                return BadRequest("Hibas vendegek szama.");

            if (page < 1 || pageSize < 1 || pageSize > 100 ||
                (long)(page - 1) * pageSize > int.MaxValue)
                return BadRequest("Hibas oldalszam vagy oldalmeret.");

            var query = _context.Rooms
                .AsNoTracking()
                .Where(x =>
                    x.IsActive &&
                    x.RoomType.Capacity >= numberOfGuests &&
                    !_context.Bookings.Any(b =>
                        b.RoomId == x.Id &&
                        b.Status != BookingStatus.Cancelled &&
                        b.CheckIn < checkOut.Value &&
                        b.CheckOut > checkIn.Value));

            switch (sortBy.ToLower())
            {
                case "price":
                    query = sortDescending
                        ? query.OrderByDescending(x => (double)x.RoomType.PricePerNight).ThenBy(x => x.Id)
                        : query.OrderBy(x => (double)x.RoomType.PricePerNight).ThenBy(x => x.Id);
                    break;

                case "number":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Number).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Number).ThenBy(x => x.Id);
                    break;

                case "capacity":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.RoomType.Capacity).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.RoomType.Capacity).ThenBy(x => x.Id);
                    break;

                default:
                    return BadRequest("Ismeretlen rendezesi mezo.");
            }

            var count = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(x => new RoomDto
                {
                    Id = x.Id,
                    Number = x.Number,
                    Floor = x.Floor,
                    RoomTypeId = x.RoomTypeId,
                    RoomTypeName = x.RoomType.Name,
                    Capacity = x.RoomType.Capacity,
                    PricePerNight = x.RoomType.PricePerNight,
                    IsActive = x.IsActive
                })
                .ToListAsync();

            return Ok(new PagedResultDto<RoomDto>
            {
                Items = items,
                Page = page,
                PageSize = pageSize,
                TotalCount = count,
                TotalPages = (int)Math.Ceiling((double)count / pageSize)
            });
        }
    }
}
