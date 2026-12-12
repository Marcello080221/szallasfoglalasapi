using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Reviews;

namespace SzallasfoglalasAPI.Services
{
    public class ReviewService
    {
        private readonly AppDbContext _context;

        public ReviewService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<PagedResultDto<ReviewDto>> GetAllAsync(ReviewQueryDto query)
        {
            var reviews = GetReviewDtos();
            var totalCount = await reviews.CountAsync();
            var sorted = query.SortBy.ToLowerInvariant() switch
            {
                "id" => query.SortDescending ? reviews.OrderByDescending(r => r.Id) : reviews.OrderBy(r => r.Id),
                "rating" => query.SortDescending ? reviews.OrderByDescending(r => r.Rating) : reviews.OrderBy(r => r.Rating),
                "createdat" => query.SortDescending ? reviews.OrderByDescending(r => r.CreatedAt) : reviews.OrderBy(r => r.CreatedAt),
                _ => throw new ArgumentException("Ismeretlen rendezési mező.", nameof(query.SortBy))
            };

            var skip = checked((query.Page - 1) * query.PageSize);
            var items = await sorted.ThenBy(r => r.Id)
                .Skip(skip)
                .Take(query.PageSize)
                .ToListAsync();

            return new PagedResultDto<ReviewDto>
            {
                Items = items,
                Page = query.Page,
                PageSize = query.PageSize,
                TotalCount = totalCount,
                TotalPages = (int)Math.Ceiling((double)totalCount / query.PageSize)
            };
        }

        public async Task<ReviewDto?> GetByIdAsync(int id)
        {
            return await GetReviewDtos().SingleOrDefaultAsync(r => r.Id == id);
        }

        public async Task<ReviewDto?> GetByBookingIdAsync(int bookingId)
        {
            return await GetReviewDtos().SingleOrDefaultAsync(r => r.BookingId == bookingId);
        }

        private IQueryable<ReviewDto> GetReviewDtos()
        {
            return _context.Reviews
                .AsNoTracking()
                .Select(review => new ReviewDto
                {
                    Id = review.Id,
                    BookingId = review.BookingId,
                    Rating = review.Rating,
                    Comment = review.Comment,
                    CreatedAt = review.CreatedAt
                });
        }
    }
}
