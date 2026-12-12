using Microsoft.EntityFrameworkCore;
using SzallasfoglalasAPI.DTOs.Bookings;
using SzallasfoglalasAPI.Models;
using SzallasfoglalasAPI.Services;
using static SzallasfoglalasAPI.Models.BookingStatus;

namespace SzallasfoglalasAPI.Tests;

public class BookingServiceTests : TestDatabase
{
    private BookingService Service => new(Db);

    private CreateBookingDto Request(int start = 10) => new()
    {
        GuestId = Guests[0].Id, RoomId = Active.Id, NumberOfGuests = 2,
        CheckIn = Today.AddDays(start), CheckOut = Today.AddDays(start + 3)
    };

    private UpdateBookingDto Change() => new()
    {
        RoomId = Active.Id, NumberOfGuests = 2,
        CheckIn = Today.AddDays(11), CheckOut = Today.AddDays(15)
    };

    private async Task AssertSaved(BookingResult result, BookingStatus status)
    {
        Assert.Null(result.Error);
        var dto = Assert.IsType<BookingDto>(result.Booking);
        Assert.Equal(status, dto.Status);
        var saved = await Db.Bookings.AsNoTracking().SingleAsync(b => b.Id == dto.Id);
        Assert.Equivalent(dto, saved);
    }

    private async Task AssertRejected(BookingResult result, BookingError error, params Booking[] original)
    {
        Assert.Equal(error, result.Error);
        Assert.Null(result.Booking);
        Assert.Equivalent(original, await Db.Bookings.AsNoTracking().ToArrayAsync(), strict: true);
    }

    [Fact]
    public async Task Create_SavesPendingBookingWithPriceForThreeNights()
    {
        var request = Request();

        var result = await Service.CreateAsync(request);

        await AssertSaved(result, Pending);
        Assert.Equivalent(request, result.Booking);
        Assert.Equal(36001.50m, result.Booking!.TotalPrice);
        Assert.Equal(1, await Db.Bookings.CountAsync());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Create_RejectsNonPositiveStay(int nights)
    {
        var request = Request();
        request.CheckOut = request.CheckIn!.Value.AddDays(nights);

        var result = await Service.CreateAsync(request);

        await AssertRejected(result, BookingError.InvalidInput);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Create_RejectsMissingGuestOrRoom(bool missingGuest)
    {
        var request = Request();
        if (missingGuest)
            request.GuestId = Guests.Max(g => g.Id) + 1;
        else
            request.RoomId = await Db.Rooms.MaxAsync(r => r.Id) + 1;

        var result = await Service.CreateAsync(request);

        await AssertRejected(result, BookingError.NotFound);
    }

    [Fact]
    public async Task Create_RejectsInactiveRoom()
    {
        var request = Request();
        request.RoomId = Inactive.Id;

        var result = await Service.CreateAsync(request);

        await AssertRejected(result, BookingError.Conflict);
    }

    [Fact]
    public async Task Create_RejectsTooManyGuests()
    {
        var request = Request();
        request.NumberOfGuests = Active.RoomType.Capacity + 1;

        var result = await Service.CreateAsync(request);

        await AssertRejected(result, BookingError.InvalidInput);
    }

    [Theory]
    [InlineData(8)]
    [InlineData(10)]
    [InlineData(11)]
    public async Task Create_RejectsOverlappingStay(int start)
    {
        var existing = await AddBooking(Confirmed);

        var result = await Service.CreateAsync(Request(start));

        await AssertRejected(result, BookingError.Conflict, existing);
    }

    [Theory]
    [InlineData(7)]
    [InlineData(12)]
    public async Task Create_AllowsStaysSharingOnlyABoundary(int start)
    {
        await AddBooking(Confirmed);

        var result = await Service.CreateAsync(Request(start));

        await AssertSaved(result, Pending);
        Assert.Equal(2, await Db.Bookings.CountAsync());
    }

    [Fact]
    public async Task Update_ExcludesOwnStayAndRecalculatesPriceForChangedDates()
    {
        var booking = await AddBooking(Confirmed);
        var change = Change();

        var result = await Service.UpdateAsync(booking.Id, change);

        await AssertSaved(result, Confirmed);
        Assert.Equal(booking.Id, result.Booking!.Id);
        Assert.Equivalent(change, result.Booking);
        Assert.Equal(48002m, result.Booking.TotalPrice);
    }

    [Fact]
    public async Task Update_RejectsOverlapAndPreservesBothRows()
    {
        var booking = await AddBooking(Pending);
        var other = await AddBooking(Confirmed, 14);

        var result = await Service.UpdateAsync(booking.Id, Change());

        await AssertRejected(result, BookingError.Conflict, booking, other);
    }

    [Theory]
    [InlineData(CheckedOut, -5)]
    [InlineData(Cancelled, 10)]
    public async Task Update_RejectsFinalStates(BookingStatus status, int start)
    {
        var booking = await AddBooking(status, start);

        var result = await Service.UpdateAsync(booking.Id, Change());

        await AssertRejected(result, BookingError.Conflict, booking);
    }

    [Theory]
    [InlineData(Pending, Confirmed)]
    [InlineData(Confirmed, CheckedIn)]
    [InlineData(CheckedIn, CheckedOut)]
    [InlineData(Confirmed, Confirmed)]
    public async Task UpdateStatus_AcceptsNextOrSameState(BookingStatus current, BookingStatus next)
    {
        var booking = await AddBooking(current);

        var result = await Service.UpdateStatusAsync(booking.Id, new() { Status = next });

        await AssertSaved(result, next);
        Assert.Equal(booking.Id, result.Booking!.Id);
    }

    [Theory]
    [InlineData(Pending, CheckedIn)]
    [InlineData(Confirmed, Pending)]
    [InlineData(CheckedOut, CheckedIn)]
    [InlineData(Cancelled, Confirmed)]
    [InlineData(Pending, Cancelled)]
    [InlineData(Confirmed, Cancelled)]
    public async Task UpdateStatus_RejectsInvalidTransitionsIncludingDirectCancellation(
        BookingStatus current, BookingStatus next)
    {
        var booking = await AddBooking(current);

        var result = await Service.UpdateStatusAsync(booking.Id, new() { Status = next });

        await AssertRejected(result, BookingError.Conflict, booking);
    }

    [Theory]
    [InlineData(Pending)]
    [InlineData(Confirmed)]
    public async Task Cancel_AllowsFutureStayAndRepeatedCancellation(BookingStatus status)
    {
        var booking = await AddBooking(status);

        var result = await Service.CancelAsync(booking.Id);
        await AssertSaved(result, Cancelled);

        var repeated = await Service.CancelAsync(booking.Id);
        await AssertSaved(repeated, Cancelled);
        Assert.Equivalent(result.Booking, repeated.Booking);
    }

    [Theory]
    [InlineData(Pending, 0)]
    [InlineData(Confirmed, -1)]
    [InlineData(CheckedIn, 10)]
    [InlineData(CheckedOut, 10)]
    public async Task Cancel_RejectsLateRequestsOrIneligibleStates(BookingStatus status, int start)
    {
        // Jövőbeli dátummal külön ellenőrizhető az állapot miatti tiltás.
        var booking = await AddBooking(status, start);

        var result = await Service.CancelAsync(booking.Id);

        await AssertRejected(result, BookingError.Conflict, booking);
    }

    [Fact]
    public async Task Create_IgnoresCancelledBookingWhenRebookingSamePeriod()
    {
        var original = await AddBooking(Confirmed, nights: 3);
        await AssertSaved(await Service.CancelAsync(original.Id), Cancelled);

        var result = await Service.CreateAsync(Request());

        await AssertSaved(result, Pending);
        Assert.NotEqual(original.Id, result.Booking!.Id);
        Assert.Equal(Cancelled, (await Db.Bookings.AsNoTracking().SingleAsync(b => b.Id == original.Id)).Status);
    }

    [Fact]
    public async Task GetAll_FiltersByGuest()
    {
        await AddBooking(Pending);
        var expected = await AddBooking(Confirmed, 15, guest: Guests[1]);

        var page = await Service.GetAllAsync(new() { GuestId = Guests[1].Id });

        Assert.Equal(expected.Id, Assert.Single(page.Items).Id);
        Assert.Equal(1, page.TotalCount);
    }

    [Fact]
    public async Task GetAll_CombinesStatusWithExclusiveIntervalBoundaries()
    {
        await AddBooking(Confirmed, 8);
        var expected = await AddBooking(Confirmed, 10, 4);
        await AddBooking(Pending, 11, room: Single);
        await AddBooking(Confirmed, 14);

        var page = await Service.GetAllAsync(new()
        {
            Status = Confirmed, From = Today.AddDays(10), To = Today.AddDays(14)
        });

        Assert.Equal(expected.Id, Assert.Single(page.Items).Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GetAll_SortsPricesNumericallyAndBreaksTiesByAscendingId(bool descending)
    {
        var first = await AddBooking(Pending, 10, 1);
        var expensive = await AddBooking(Pending, 14, 3);
        var second = await AddBooking(Confirmed, 12, 1);
        var cheap = await AddBooking(Confirmed, 18, 1, room: Single);

        var page = await Service.GetAllAsync(new() { SortBy = "totalPrice", SortDescending = descending });

        var expected = descending
            ? new[] { expensive.Id, first.Id, second.Id, cheap.Id }
            : new[] { cheap.Id, first.Id, second.Id, expensive.Id };
        Assert.Equal(expected, page.Items.Select(b => b.Id));
    }

    [Fact]
    public async Task GetAll_ReturnsPartialLastPageWithFullCounts()
    {
        var latest = await AddBooking(Pending, 20);
        await AddBooking(Pending, 10);
        await AddBooking(Pending, 15);

        var page = await Service.GetAllAsync(new() { SortBy = "checkIn", Page = 2, PageSize = 2 });

        Assert.Equal(latest.Id, Assert.Single(page.Items).Id);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(2, page.Page);
        Assert.Equal(2, page.PageSize);
    }

    [Fact]
    public async Task GetAll_ReturnsEmptyPageWhenFilterExcludesAllRows()
    {
        await AddBooking(Pending);

        var page = await Service.GetAllAsync(new() { Status = Confirmed });

        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
        Assert.Equal(0, page.TotalPages);
    }
}
