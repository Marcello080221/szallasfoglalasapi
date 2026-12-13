using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.RoomTypes
{
    public class RoomTypeDto
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Capacity { get; set; }
        public decimal PricePerNight { get; set; }
        public string? Description { get; set; }
    }

    public class SaveRoomTypeDto
    {
        [Required]
        [MaxLength(50)]
        public string Name { get; set; } = "";

        [Range(1, 10)]
        public int Capacity { get; set; }

        public decimal PricePerNight { get; set; }

        public string? Description { get; set; }
    }
}
