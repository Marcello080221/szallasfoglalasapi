using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Guests;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class GuestsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public GuestsController(AppDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        public async Task<IActionResult> GetAll(
            int page = 1,
            int pageSize = 10,
            string sortBy = "name",
            bool sortDescending = false,
            string? search = null)
        {
            if (page < 1 || pageSize < 1 || pageSize > 100 ||
                (long)(page - 1) * pageSize > int.MaxValue)
                return BadRequest("Hibas oldalszam vagy oldalmeret.");

            var query = _context.Guests.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                search = search.Trim().ToLower();

                query = query.Where(x =>
                    x.Name.ToLower().Contains(search) ||
                    x.Email.ToLower().Contains(search));
            }

            switch (sortBy.ToLower())
            {
                case "name":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Name).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Name).ThenBy(x => x.Id);
                    break;

                case "email":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.Email).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.Email).ThenBy(x => x.Id);
                    break;

                case "registeredat":
                    query = sortDescending
                        ? query.OrderByDescending(x => x.RegisteredAt).ThenBy(x => x.Id)
                        : query.OrderBy(x => x.RegisteredAt).ThenBy(x => x.Id);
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
                .Select(x => new GuestDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Email = x.Email,
                    Phone = x.Phone,
                    RegisteredAt = x.RegisteredAt
                })
                .ToListAsync();

            return Ok(new PagedResultDto<GuestDto>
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
            var guest = await _context.Guests.FindAsync(id);

            if (guest == null)
                return NotFound("A vendeg nem talalhato.");

            return Ok(ToDto(guest));
        }

        [HttpPost]
        public async Task<IActionResult> Create(SaveGuestDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("A nev megadasa kotelezo.");

            var email = dto.Email.Trim().ToLower();

            if (await _context.Guests.AnyAsync(x =>
                x.Email.ToLower() == email))
                return Conflict("Ez az email cim mar foglalt.");

            var guest = new Guest
            {
                Name = dto.Name.Trim(),
                Email = email,
                Phone = dto.Phone,
                RegisteredAt = DateTime.Now
            };

            _context.Guests.Add(guest);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A vendeg nem mentheto.");
            }

            return CreatedAtAction(
                nameof(GetById),
                new { id = guest.Id },
                ToDto(guest));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, SaveGuestDto dto)
        {
            var guest = await _context.Guests.FindAsync(id);

            if (guest == null)
                return NotFound("A vendeg nem talalhato.");

            if (string.IsNullOrWhiteSpace(dto.Name))
                return BadRequest("A nev megadasa kotelezo.");

            var email = dto.Email.Trim().ToLower();

            if (await _context.Guests.AnyAsync(x =>
                x.Email.ToLower() == email && x.Id != id))
                return Conflict("Ez az email cim mar foglalt.");

            guest.Name = dto.Name.Trim();
            guest.Email = email;
            guest.Phone = dto.Phone;

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A vendeg nem modosithato.");
            }

            return Ok(ToDto(guest));
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var guest = await _context.Guests.FindAsync(id);

            if (guest == null)
                return NotFound("A vendeg nem talalhato.");

            if (await _context.Bookings.AnyAsync(x => x.GuestId == id))
                return Conflict("A vendeghez foglalas tartozik.");

            _context.Guests.Remove(guest);

            try
            {
                await _context.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                return Conflict("A vendeg nem torolheto.");
            }

            return NoContent();
        }

        private static GuestDto ToDto(Guest guest)
        {
            return new GuestDto
            {
                Id = guest.Id,
                Name = guest.Name,
                Email = guest.Email,
                Phone = guest.Phone,
                RegisteredAt = guest.RegisteredAt
            };
        }
    }
}
