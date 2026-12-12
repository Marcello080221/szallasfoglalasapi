using System.ComponentModel.DataAnnotations;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.DTOs.Bookings
{
    public class UpdateBookingStatusDto
    {
        [Required]
        [EnumDataType(typeof(BookingStatus))]
        public BookingStatus? Status { get; set; }
    }
}
