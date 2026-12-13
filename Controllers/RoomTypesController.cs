using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.RoomTypes;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoomTypesController : ControllerBase
    {
        private readonly AppDbContext _context;

        public RoomTypesController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            int page = 1,
            int pageSize = 10,
            string sortBy = "name",
            bool sortDescending = false)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100 ||
                (long)(page - 1) * pageSize > int.MaxValue)
                return BadRequest("Hibas oldalszam vagy oldalmeret.");

            var query = _context.RoomTypes.AsNoTracking();

            switch (sortBy.ToLower())
            {
                case "name":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Name).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Name).ThenBy(x => x.Id);
                    break;

                case "capacity":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Capacity).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Capacity).ThenBy(x => x.Id);
                    break;

                case "price":
                    query = sortDescending
                        ? query.OrderByDescending(x => (double)x.PricePerNight).ThenBy(x => x.Id)
                        : query.OrderBy(x => (double)x.PricePerNight).ThenBy(x => x.Id);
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
                .Select(x => new RoomTypeDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Capacity = x.Capacity,
                    PricePerNight = x.PricePerNight,
                    Description = x.Description
                })
                .ToListAsync();

            return Ok(new PagedResultDto<RoomTypeDto>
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
            var roomType = await _context.RoomTypes.FindAsync(id);

            if (roomType == null)
                return NotFound("A szobatipus nem talalhato.");

            return Ok(ToDto(roomType));
        }

        [HttpPost]
        public async Task<IActionResult> Create(SaveRoomTypeDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("A nev megadasa kotelezo.");

            if (dto.PricePerNight <= 0)
                return BadRequest("Az ar legyen pozitiv.");

            var name = dto.Name.Trim();

            if (await _context.RoomTypes.AnyAsync(x => x.Name == name))
                return Conflict("Mar letezik ilyen szobatipus.");

            var roomType = new RoomType
            {
                Name = name,
                Capacity = dto.Capacity,
                PricePerNight = dto.PricePerNight,
                Description = dto.Description
            };

            _context.RoomTypes.Add(roomType);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szobatipus nem mentheto.");
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = roomType.Id },
                ToDto(roomType));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SaveRoomTypeDto dto)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);

            if (roomType == null)
                return NotFound("A szobatipus nem talalhato.");

            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("A nev megadasa kotelezo.");

            if (dto.PricePerNight <= 0)
                return BadRequest("Az ar legyen pozitiv.");

            var name = dto.Name.Trim();

            if (await _context.RoomTypes.AnyAsync(x =>
                x.Name == name && x.Id != id))
                return Conflict("Mar letezik ilyen szobatipus.");

            if (await _context.Bookings.AnyAsync(x =>
                x.Room.RoomTypeId == id &&
                x.Status != BookingStatus.Cancelled &&
                x.Status != BookingStatus.CheckedOut &&
                x.NumberOfGuests > dto.Capacity))
                return Conflict("A kapacitas nem csokkentheto.");

            roomType.Name = name;
            roomType.Capacity = dto.Capacity;
            roomType.PricePerNight = dto.PricePerNight;
            roomType.Description = dto.Description;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szobatipus nem modosithato.");
            }

            return Ok(ToDto(roomType));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var roomType = await _context.RoomTypes.FindAsync(id);

            if (roomType == null)
                return NotFound("A szobatipus nem talalhato.");

            if (await _context.Rooms.AnyAsync(x => x.RoomTypeId == id))
                return Conflict("A szobatipushoz szobak tartoznak.");

            _context.RoomTypes.Remove(roomType);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A szobatipus nem torolheto.");
            }

            return NoContent();
        }

        private static RoomTypeDto ToDto(RoomType roomType)
        {
            return new RoomTypeDto
            {
                Id = roomType.Id,
                Name = roomType.Name,
                Capacity = roomType.Capacity,
                PricePerNight = roomType.PricePerNight,
                Description = roomType.Description
            };
        }
    }
}
