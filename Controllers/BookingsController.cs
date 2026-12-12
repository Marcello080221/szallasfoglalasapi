using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SzallasfoglalasAPI.DTOs.Bookings;
using SzallasfoglalasAPI.DTOs.Common;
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

        [HttpPost]
        [ValidateBookingInput(Order = -3000)]
        public async Task<ActionResult<BookingDto>> Create(CreateBookingDto dto)
        {
            var result = await _bookingService.CreateAsync(dto);

            if (result.Booking is BookingDto booking)
            {
                return CreatedAtAction(nameof(GetById), new { id = booking.Id }, booking);
            }

            return BookingErrorResponse(result);
        }

        [HttpPut("{id:int}")]
        [ValidateBookingInput(Order = -3000, IsUpdate = true)]
        public async Task<ActionResult<BookingDto>> Update(int id, UpdateBookingDto dto)
        {
            var result = await _bookingService.UpdateAsync(id, dto);
            if (result.Booking is BookingDto booking)
            {
                return Ok(booking);
            }

            return BookingErrorResponse(result);
        }

        [HttpPatch("{id:int}/status")]
        public async Task<ActionResult<BookingDto>> UpdateStatus(int id, UpdateBookingStatusDto dto)
        {
            var result = await _bookingService.UpdateStatusAsync(id, dto);
            if (result.Booking is BookingDto booking)
            {
                return Ok(booking);
            }

            return BookingErrorResponse(result);
        }

        [HttpPatch("{id:int}/cancel")]
        public async Task<ActionResult<BookingDto>> Cancel(int id)
        {
            var result = await _bookingService.CancelAsync(id);
            if (result.Booking is BookingDto booking)
            {
                return Ok(booking);
            }

            return BookingErrorResponse(result);
        }

        private ActionResult<BookingDto> BookingErrorResponse(BookingResult result)
        {
            return result.Error switch
            {
                BookingError.InvalidInput => BadRequest(result.Message),
                BookingError.NotFound => NotFound(result.Message),
                BookingError.Conflict => Conflict(result.Message),
                BookingError.DatabaseBusy => StatusCode(StatusCodes.Status503ServiceUnavailable, result.Message),
                _ => throw new InvalidOperationException("Ismeretlen foglalási eredmény.")
            };
        }

        [HttpGet]
        public async Task<ActionResult<PagedResultDto<BookingDto>>> GetAll([FromQuery] BookingQueryDto query)
        {
            var bookings = await _bookingService.GetAllAsync(query);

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

    // A DTO hibáira az ApiController automatikus 400-as válasza előtt magyarul válaszolunk.
    internal sealed class ValidateBookingInputAttribute : ActionFilterAttribute
    {
        public bool IsUpdate { get; set; }

        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (!context.ModelState.IsValid)
            {
                var message = IsUpdate
                    ? "Adj meg pozitív szobaazonosítót és vendégszámot, valamint érvényes érkezési és távozási dátumot (ÉÉÉÉ-HH-NN)."
                    : "Adj meg pozitív vendégazonosítót, szobaazonosítót és vendégszámot, valamint érvényes érkezési és távozási dátumot (ÉÉÉÉ-HH-NN).";
                context.Result = new BadRequestObjectResult(message);
            }
        }
    }
}
