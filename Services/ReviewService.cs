using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using SzallasfoglalasAPI.DTOs.Common;
using SzallasfoglalasAPI.DTOs.Reviews;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.Services
{
    public enum ReviewError
    {
        InvalidInput,
        NotFound,
        Conflict,
        DatabaseBusy
    }

    public record ReviewResult(ReviewDto? Review, ReviewError? Error, string? Message);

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

        public async Task<ReviewResult> CreateAsync(CreateReviewDto dto)
        {
            if (dto.BookingId <= 0)
            {
                return new(null, ReviewError.InvalidInput, "A foglalás azonosítója legyen pozitív.");
            }

            if (dto.Rating < 1 || dto.Rating > 5)
            {
                return new(null, ReviewError.InvalidInput, "A pontszám 1 és 5 között legyen.");
            }

            const string duplicateMessage = "Ehhez a foglaláshoz már tartozik értékelés.";
            try
            {
                await using var transaction = await _context.Database.BeginTransactionAsync();
                var booking = await _context.Bookings.AsNoTracking()
                    .FirstOrDefaultAsync(b => b.Id == dto.BookingId);

                if (booking == null)
                {
                    return new(null, ReviewError.NotFound, "A megadott foglalás nem található.");
                }

                if (booking.Status != BookingStatus.CheckedOut)
                {
                    return new(null, ReviewError.Conflict, "A foglalás csak kijelentkezés után értékelhető.");
                }

                if (await _context.Reviews.AnyAsync(r => r.BookingId == dto.BookingId))
                {
                    return new(null, ReviewError.Conflict, duplicateMessage);
                }

                var review = new Review
                {
                    BookingId = dto.BookingId,
                    Rating = dto.Rating,
                    Comment = dto.Comment,
                    CreatedAt = DateTime.Now
                };

                _context.Reviews.Add(review);
                await _context.SaveChangesAsync();

                var savedReview = await GetReviewDtos().SingleAsync(r => r.Id == review.Id);
                await transaction.CommitAsync();
                return new(savedReview, null, null);
            }
            catch (DbUpdateException ex) when (
                ex.GetBaseException() is SqliteException { SqliteExtendedErrorCode: 2067 } sqlite &&
                sqlite.Message.Contains("UNIQUE constraint failed: Reviews.BookingId"))
            {
                return new(null, ReviewError.Conflict, duplicateMessage);
            }
            catch (Exception ex) when (ex.GetBaseException() is SqliteException { SqliteErrorCode: 5 or 6 })
            {
                return new(null, ReviewError.DatabaseBusy, "Az adatbázis foglalt. Próbáld újra később.");
            }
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
