using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.DTOs.Reviews;
using SzallasfoglalasAPI.Models;
using SzallasfoglalasAPI.Services;
using static SzallasfoglalasAPI.Models.BookingStatus;

namespace SzallasfoglalasAPI.Tests;

public class ReviewServiceTests : TestDatabase
{
    private ReviewService Service => new(Db);

    private async Task AssertRejected(ReviewResult result, ReviewError error)
    {
        Assert.Equal(error, result.Error);
        Assert.Null(result.Review);
        Assert.Empty(await Db.Reviews.AsNoTracking().ToListAsync());
    }

    [Theory]
    [InlineData(1, "Túl zajos volt a szoba.")]
    [InlineData(5, null)]
    public async Task Create_SavesBoundaryRatingAndOptionalCommentAndSupportsBothLookups(
        int rating, string? comment)
    {
        var booking = await AddBooking(CheckedOut, -5);
        var request = new CreateReviewDto { BookingId = booking.Id, Rating = rating, Comment = comment };

        var result = await Service.CreateAsync(request);

        Assert.Null(result.Error);
        var dto = Assert.IsType<ReviewDto>(result.Review);
        Assert.Equivalent(request, dto);
        Assert.Equivalent(dto, await Db.Reviews.AsNoTracking().SingleAsync());
        Db.ChangeTracker.Clear();
        Assert.Equivalent(dto, await Service.GetByIdAsync(dto.Id), strict: true);
        Assert.Equivalent(dto, await Service.GetByBookingIdAsync(booking.Id), strict: true);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(6)]
    public async Task Create_RejectsOutOfRangeRatings(int rating)
    {
        var booking = await AddBooking(CheckedOut, -5);

        var result = await Service.CreateAsync(new() { BookingId = booking.Id, Rating = rating });

        await AssertRejected(result, ReviewError.InvalidInput);
    }

    [Fact]
    public async Task Create_RejectsMissingBooking()
    {
        var booking = await AddBooking(CheckedOut, -5);

        var result = await Service.CreateAsync(new() { BookingId = booking.Id + 1, Rating = 4 });

        await AssertRejected(result, ReviewError.NotFound);
    }

    [Theory]
    [InlineData(Pending)]
    [InlineData(Confirmed)]
    [InlineData(CheckedIn)]
    [InlineData(Cancelled)]
    public async Task Create_RejectsBookingsWithoutCheckout(BookingStatus status)
    {
        var booking = await AddBooking(status, status == CheckedIn ? -1 : 10);

        var result = await Service.CreateAsync(new() { BookingId = booking.Id, Rating = 4 });

        await AssertRejected(result, ReviewError.Conflict);
    }

    private async Task<Review> AddReview(int start, int rating)
    {
        var booking = await AddBooking(CheckedOut, start);
        var review = new Review
        {
            BookingId = booking.Id, Rating = rating,
            CreatedAt = booking.CheckOut.ToDateTime(new TimeOnly(15, 0))
        };
        Db.Reviews.Add(review);
        await Db.SaveChangesAsync();
        Db.ChangeTracker.Clear();
        return review;
    }

    [Fact]
    public async Task Create_RejectsDuplicateAndPreservesOriginalReview()
    {
        var original = await AddReview(-5, 5);

        var result = await Service.CreateAsync(new() { BookingId = original.BookingId, Rating = 2 });

        Assert.Equal(ReviewError.Conflict, result.Error);
        Assert.Null(result.Review);
        Assert.Equivalent(original, await Db.Reviews.AsNoTracking().SingleAsync(), strict: true);
    }

    [Fact]
    public async Task SaveChanges_EnforcesUniqueBookingIdEvenWithoutService()
    {
        var original = await AddReview(-5, 5);
        Db.Reviews.Add(new Review { BookingId = original.BookingId, Rating = 2 });

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => Db.SaveChangesAsync());

        var sqlite = Assert.IsType<SqliteException>(error.InnerException);
        Assert.Equal(2067, sqlite.SqliteExtendedErrorCode); // SQLITE_CONSTRAINT_UNIQUE
        Assert.Contains("Reviews.BookingId", sqlite.Message);
        Assert.Equivalent(original, await Db.Reviews.AsNoTracking().SingleAsync(), strict: true);
    }

    [Fact]
    public async Task GetAll_SortsByRatingThenIdAndPaginates()
    {
        var first = await AddReview(-10, 4);
        await AddReview(-5, 2);
        var second = await AddReview(-15, 4);

        var page = await Service.GetAllAsync(new() { SortBy = "rating", PageSize = 2, SortDescending = true });

        Assert.Equal(new[] { first.Id, second.Id }, page.Items.Select(r => r.Id));
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }

    [Fact]
    public async Task GetAll_ReturnsOldestReviewOnSecondPageOfDescendingDates()
    {
        await AddReview(-10, 3);
        var oldest = await AddReview(-15, 5);
        await AddReview(-5, 4);

        var page = await Service.GetAllAsync(new()
        {
            SortBy = "createdAt", SortDescending = true, Page = 2, PageSize = 2
        });

        Assert.Equal(oldest.Id, Assert.Single(page.Items).Id);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
    }
}
