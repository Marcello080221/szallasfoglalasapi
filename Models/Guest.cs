using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.Models
{
    public class Guest
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = "";

        [Required]
        [EmailAddress]
        public string Email { get; set; } = "";

        public string? Phone { get; set; }

        public DateTime RegisteredAt { get; set; } = DateTime.Now;
    }
}