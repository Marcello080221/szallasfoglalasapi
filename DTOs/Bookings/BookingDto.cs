using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.DTOs.Bookings
{
    public class BookingDto
    {
        public int Id { get; set; }

        public int GuestId { get; set; }

        public int RoomId { get; set; }

        public DateOnly CheckIn { get; set; }

        public DateOnly CheckOut { get; set; }

        public int NumberOfGuests { get; set; }

        public BookingStatus Status { get; set; }

        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}
