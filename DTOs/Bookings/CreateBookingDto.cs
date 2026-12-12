using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.Bookings
{
    public class CreateBookingDto
    {
        [Range(1, int.MaxValue)]
        public int GuestId { get; set; }

        [Range(1, int.MaxValue)]
        public int RoomId { get; set; }

        [Required]
        public DateOnly? CheckIn { get; set; }

        [Required]
        public DateOnly? CheckOut { get; set; }

        [Range(1, int.MaxValue)]
        public int NumberOfGuests { get; set; }
    }
}
