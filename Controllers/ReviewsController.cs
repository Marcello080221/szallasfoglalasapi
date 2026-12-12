using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Reviews;
using SzallasfoglalasAPI.Services;

namespace SzallasfoglalasAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReviewsController : ControllerBase
    {
        private readonly ReviewService _reviewService;

        public ReviewsController(ReviewService reviewService)
        {
            _reviewService = reviewService;
        }

        [HttpPost]
        public async Task<ActionResult<ReviewDto>> Create(CreateReviewDto dto)
        {
            var result = await _reviewService.CreateAsync(dto);
            if (result.Review is ReviewDto review)
            {
                return CreatedAtAction(nameof(GetById), new { id = review.Id }, review);
            }

            return result.Error switch
            {
                ReviewError.InvalidInput => BadRequest(result.Message),
                ReviewError.NotFound => NotFound(result.Message),
                ReviewError.Conflict => Conflict(result.Message),
                ReviewError.DatabaseBusy => StatusCode(StatusCodes.Status503ServiceUnavailable, result.Message),
                _ => throw new InvalidOperationException("Ismeretlen értékelési eredmény.")
            };
        }

        [HttpGet]
        [ValidateReviewQuery(Order = -3000)]
        public async Task<ActionResult<PagedResultDto<ReviewDto>>> GetAll([FromQuery] ReviewQueryDto query)
        {
            return Ok(await _reviewService.GetAllAsync(query));
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<ReviewDto>> GetById(int id)
        {
            if (id <= 0)
            {
                return BadRequest("Az értékelés azonosítója legyen pozitív.");
            }

            var review = await _reviewService.GetByIdAsync(id);
            if (review == null)
            {
                return NotFound("A megadott azonosítóval nem található értékelés.");
            }

            return Ok(review);
        }

        [HttpGet("booking/{bookingId:int}")]
        public async Task<ActionResult<ReviewDto>> GetByBookingId(int bookingId)
        {
            if (bookingId <= 0)
            {
                return BadRequest("A foglalás azonosítója legyen pozitív.");
            }

            var review = await _reviewService.GetByBookingIdAsync(bookingId);
            if (review == null)
            {
                return NotFound("A megadott foglaláshoz nem található értékelés.");
            }

            return Ok(review);
        }
    }

    // A típuskonverziós hibákat az ApiController automatikus 400-as válasza előtt kezeljük.
    internal sealed class ValidateReviewQueryAttribute : ActionFilterAttribute
    {
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            if (context.ModelState.IsValid)
            {
                return;
            }

            var query = context.HttpContext.Request.Query;
            if (query.TryGetValue("Page", out var page) && !int.TryParse(page, out _))
            {
                context.Result = new BadRequestObjectResult("Az oldalszám pozitív egész szám legyen.");
            }
            else if (query.TryGetValue("PageSize", out var size) && !int.TryParse(size, out _))
            {
                context.Result = new BadRequestObjectResult("Az oldalméret 1 és 100 közötti egész szám legyen.");
            }
            else if (query.TryGetValue("SortDescending", out var descending) && !bool.TryParse(descending, out _))
            {
                context.Result = new BadRequestObjectResult("A SortDescending értéke true vagy false lehet.");
            }
        }
    }
}
