using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.Models
{
    public class RoomType
    {
        public int Id { get; set; }

        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = "";

        [Range(1, 10)]
        public int Capacity { get; set; }

        public decimal PricePerNight { get; set; }

        public string? Description { get; set; }
    }
}