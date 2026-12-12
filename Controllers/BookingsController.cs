using Microsoft.AspNetCore.Mvc;
using SzallasfoglalasAPI.DTOs.Bookings;
using SzallasfoglalasAPI.Services;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BookingsController : ControllerBase
    {
        private readonly BookingService _bookingService;

        public BookingsController(BookingService bookingService)
        {
            _bookingService = bookingService;
        }

        [HttpGet]
        public async Task<ActionResult<List<BookingDto>>> GetAll()
        {
            var bookings = await _bookingService.GetAllAsync();

            return Ok(bookings);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<BookingDto>> GetById(int id)
        {
            var booking = await _bookingService.GetByIdAsync(id);

            if (booking == null)
            {
                return NotFound("A megadott azonosítóval nem található foglalás.");
            }

            return Ok(booking);
        }
    }
}
