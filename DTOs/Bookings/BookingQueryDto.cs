using System.ComponentModel.DataAnnotations;
using SzallasfoglalasAPI.Models;

namespace SzallasfoglalasAPI.DTOs.Bookings
{
    public class BookingQueryDto : IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "A vendég azonosítója legyen pozitív.")]
        public int? GuestId { get; set; }

        [EnumDataType(typeof(BookingStatus), ErrorMessage = "Érvénytelen foglalási állapot.")]
        public BookingStatus? Status { get; set; }

        public DateOnly? From { get; set; }
        public DateOnly? To { get; set; }

        [Required(ErrorMessage = "A rendezési mező nem lehet üres.")]
        [RegularExpression("(?i)^(id|checkIn|checkOut|createdAt|numberOfGuests|status|totalPrice)$",
            ErrorMessage = "A rendezési mező id, checkIn, checkOut, createdAt, numberOfGuests, status vagy totalPrice lehet.")]
        public string SortBy { get; set; } = "id";

        public bool SortDescending { get; set; } = false;

        [Range(1, int.MaxValue, ErrorMessage = "Az oldalszám legalább 1 legyen.")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Az oldalméret 1 és 100 között legyen.")]
        public int PageSize { get; set; } = 10;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (From.HasValue && To.HasValue && To <= From)
            {
                yield return new ValidationResult("A záródátum legyen későbbi a kezdődátumnál.", new[] { nameof(To) });
            }

            if ((Page - 1L) * PageSize > int.MaxValue)
            {
                yield return new ValidationResult("A megadott oldalmérethez túl nagy az oldalszám.", new[] { nameof(Page) });
            }
        }
    }
}
