using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.Guests
{
    public class GuestDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public string Email { get; set; } = "";
        public string? Phone { get; set; }
        public DateTime RegisteredAt { get; set; }
    }

    public class SaveGuestDto
    {
        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        public string? Phone { get; set; }
    }
}
