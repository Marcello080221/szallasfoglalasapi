using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Rooms;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RoomsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            int page = 1,
            int pageSize = 10,
            string sortBy = "number",
            bool sortDescending = false,
            bool? isActive = null,
            int? roomTypeId = null)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100 ||
                (long)(page - 1) * pageSize > int.MaxValue)
                return BadRequest("Hibas oldalszam vagy oldalmeret.");

            var query = _context.Rooms.AsNoTracking();

            if (isActive.HasValue)
                query = query.Where(x => x.IsActive == isActive.Value);

            if (roomTypeId.HasValue)
                query = query.Where(x => x.RoomTypeId == roomTypeId.Value);

            switch (sortBy.ToLower())
            {
                case "number":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Number).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Number).ThenBy(x => x.Id);
                    break;

                case "floor":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Floor).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Floor).ThenBy(x => x.Id);
                    break;

                case "capacity":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.RoomType.Capacity).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.RoomType.Capacity).ThenBy(x => x.Id);
                    break;

                case "price":
                    query = sortDescending
                        ? query.OrderByDescending(x => (double)x.RoomType.PricePerNight).ThenBy(x => x.Id)
                        : query.OrderBy(x => (double)x.RoomType.PricePerNight).ThenBy(x => x.Id);
                    break;

                case "id":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Id)
                        : query.OrderBy(x => x.Id);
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

        [HttpGet("{id:int}")]
        public async Task<IActionResult> GetById(int id)
        {
            var room = await _context.Rooms
                .Include(x => x.RoomType)
                .FirstOrDefaultAsync(x => x.Id == id);

            if (room == null)
                return NotFound("A szoba nem talalhato.");

            return Ok(ToDto(room));
        }

        [HttpPost]
        public async Task<IActionResult> Create(SaveRoomDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Number))
                return BadRequest("A szobaszam megadasa kotelezo.");

            var number = dto.Number.Trim();

            if (await _context.Rooms.AnyAsync(x => x.Number == number))
                return Conflict("Mar letezik ilyen szobaszam.");

            var roomType = await _context.RoomTypes.FindAsync(dto.RoomTypeId);

            if (roomType == null)
                return BadRequest("A szobatipus nem letezik.");

            var room = new Room
            {
                Number = number,
                Floor = dto.Floor,
                RoomTypeId = dto.RoomTypeId,
                RoomType = roomType,
                IsActive = dto.IsActive
            };

            _context.Rooms.Add(room);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szoba nem mentheto.");
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = room.Id },
                ToDto(room));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SaveRoomDto dto)
        {
            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
                return NotFound("A szoba nem talalhato.");

            if (string.IsNullOrWhiteSpace(dto.Number))
                return BadRequest("A szobaszam megadasa kotelezo.");

            var number = dto.Number.Trim();

            if (await _context.Rooms.AnyAsync(x =>
                x.Number == number && x.Id != id))
                return Conflict("Mar letezik ilyen szobaszam.");

            var roomType = await _context.RoomTypes.FindAsync(dto.RoomTypeId);

            if (roomType == null)
                return BadRequest("A szobatipus nem letezik.");

            var hasBookings = await _context.Bookings.AnyAsync(x =>
                x.RoomId == id &&
                x.Status != BookingStatus.Cancelled &&
                x.Status != BookingStatus.CheckedOut);

            if (!dto.IsActive && hasBookings)
                return Conflict("A szobahoz aktiv foglalas tartozik.");

            if (await _context.Bookings.AnyAsync(x =>
                x.RoomId == id &&
                x.Status != BookingStatus.Cancelled &&
                x.Status != BookingStatus.CheckedOut &&
                x.NumberOfGuests > roomType.Capacity))
                return Conflict("Az uj szobatipus kapacitasa nem elegendo.");

            room.Number = number;
            room.Floor = dto.Floor;
            room.RoomTypeId = dto.RoomTypeId;
            room.RoomType = roomType;
            room.IsActive = dto.IsActive;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szoba nem modosithato.");
            }

            return Ok(ToDto(room));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var room = await _context.Rooms.FindAsync(id);

            if (room == null)
                return NotFound("A szoba nem talalhato.");

            if (await _context.Bookings.AnyAsync(x => x.RoomId == id))
                return Conflict("A szobahoz foglalas tartozik.");

            _context.Rooms.Remove(room);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szoba nem torolheto.");
            }

            return NoContent();
        }

        private static RoomDto ToDto(Room room)
        {
            return new RoomDto
            {
                Id = room.Id,
                Number = room.Number,
                Floor = room.Floor,
                RoomTypeId = room.RoomTypeId,
                RoomTypeName = room.RoomType.Name,
                Capacity = room.RoomType.Capacity,
                PricePerNight = room.RoomType.PricePerNight,
                IsActive = room.IsActive
            };
        }
    }
}
