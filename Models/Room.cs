using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required]
        public string Number { get; set; } = "";

        public int Floor { get; set; }

        public int RoomTypeId { get; set; }

        public bool IsActive { get; set; } = true;

        public RoomType RoomType { get; set; } = null!;
    }
}