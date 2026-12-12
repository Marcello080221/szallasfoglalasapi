using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.Data;
using static SzallasfoglalasAPI.Models.BookingStatus;

namespace SzallasfoglalasAPI.Tests;

public class BookingDataSeederTests : TestDatabase
{
    [Fact]
    public async Task Seed_CreatesTenValidBookingsAndThreeDistinctReviews()
    {
        await BookingDataSeeder.SeedAsync(Db);

        var bookings = await Db.Bookings.AsNoTracking()
            .Include(b => b.Room).ThenInclude(r => r.RoomType).ToListAsync();
        var reviews = await Db.Reviews.AsNoTracking().Include(r => r.Booking).ToListAsync();

        Assert.Equal(10, bookings.Count);
        Assert.Equal(2, bookings.Count(b => b.Status == Pending));
        Assert.Equal(2, bookings.Count(b => b.Status == Confirmed));
        Assert.Single(bookings, b => b.Status == CheckedIn);
        Assert.Equal(4, bookings.Count(b => b.Status == CheckedOut));
        Assert.Single(bookings, b => b.Status == Cancelled);
        Assert.Equal(5, bookings.Select(b => b.GuestId).Distinct().Count());
        Assert.Equal(2, bookings.Select(b => b.RoomId).Distinct().Count());

        foreach (var b in bookings)
        {
            Assert.Contains(Guests, g => g.Id == b.GuestId);
            Assert.True(b.Room.IsActive);
            var type = b.Room.RoomType;
            Assert.InRange(b.NumberOfGuests, 1, type.Capacity);
            Assert.True(b.CheckIn < b.CheckOut);
            Assert.Equal((b.CheckOut.DayNumber - b.CheckIn.DayNumber) * type.PricePerNight, b.TotalPrice);
            Assert.True(b.CreatedAt <= DateTime.Now);
            Assert.True(DateOnly.FromDateTime(b.CreatedAt) <= b.CheckIn);

            if (b.Status == CheckedOut)
                Assert.True(b.CheckOut < Today);
            if (b.Status == CheckedIn)
                Assert.True(b.CheckIn <= Today && Today < b.CheckOut);
            if (b.Status is Pending or Confirmed)
                Assert.True(b.CheckIn > Today);

            if (b.Status != Cancelled)
                Assert.DoesNotContain(bookings, other => other.Id != b.Id && other.Status != Cancelled
                    && other.RoomId == b.RoomId && other.CheckIn < b.CheckOut && other.CheckOut > b.CheckIn);
        }

        Assert.Equal(3, reviews.Count);
        Assert.Equal(3, reviews.Select(r => r.BookingId).Distinct().Count());
        Assert.Equal(new[] { 3, 4, 5 }, reviews.Select(r => r.Rating).Order());
        Assert.Contains(reviews, r => r.Comment == null);
        Assert.Contains(reviews, r => !string.IsNullOrWhiteSpace(r.Comment));
        Assert.Single(bookings, b => b.Status == CheckedOut && reviews.All(r => r.BookingId != b.Id));
        foreach (var review in reviews)
        {
            Assert.Equal(CheckedOut, review.Booking.Status);
            Assert.True(DateOnly.FromDateTime(review.CreatedAt) >= review.Booking.CheckOut);
            Assert.True(review.CreatedAt <= DateTime.Now);
        }
    }

    [Fact]
    public async Task Seed_SecondRunLeavesAllStoredRowsUnchanged()
    {
        await BookingDataSeeder.SeedAsync(Db);
        var bookings = await Db.Bookings.AsNoTracking().ToArrayAsync();
        var reviews = await Db.Reviews.AsNoTracking().ToArrayAsync();
        Db.ChangeTracker.Clear();

        await BookingDataSeeder.SeedAsync(Db);

        Assert.Equivalent(bookings, await Db.Bookings.AsNoTracking().ToArrayAsync(), strict: true);
        Assert.Equivalent(reviews, await Db.Reviews.AsNoTracking().ToArrayAsync(), strict: true);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Seed_RejectsMissingGuestsOrActiveRoomsWithoutWritingRows(bool missingGuests)
    {
        if (missingGuests)
            await Db.Guests.ExecuteDeleteAsync();
        else
            await Db.Rooms.ExecuteUpdateAsync(setters => setters.SetProperty(r => r.IsActive, false));

        await Assert.ThrowsAsync<InvalidOperationException>(() => BookingDataSeeder.SeedAsync(Db));

        Assert.False(await Db.Bookings.AnyAsync());
        Assert.False(await Db.Reviews.AnyAsync());
    }

    [Fact]
    public async Task Seed_RollsBackBookingsWhenReviewInsertFails()
    {
        await Db.Database.ExecuteSqlRawAsync("""
            CREATE TEMP TRIGGER reject_review BEFORE INSERT ON Reviews
            BEGIN SELECT RAISE(ABORT, 'Review insert failed'); END;
            """);

        var error = await Assert.ThrowsAsync<DbUpdateException>(() => BookingDataSeeder.SeedAsync(Db));

        Assert.Contains("Review insert failed", error.GetBaseException().Message);
        Assert.False(await Db.Bookings.AnyAsync());
        Assert.False(await Db.Reviews.AnyAsync());
    }
}
