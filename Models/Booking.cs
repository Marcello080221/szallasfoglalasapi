using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.Models
{
    public class Booking
    {
        public int Id { get; set; }

        public int GuestId { get; set; }

        public int RoomId { get; set; }

        public DateOnly CheckIn { get; set; }

        public DateOnly CheckOut { get; set; }

        [Range(1, int.MaxValue)]
        public int NumberOfGuests { get; set; }

        public BookingStatus Status { get; set; } = BookingStatus.Pending;

        public decimal TotalPrice { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public Guest Guest { get; set; } = null!;

        public Room Room { get; set; } = null!;
    }
}