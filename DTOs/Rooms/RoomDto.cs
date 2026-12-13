using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.Rooms
{
    public class RoomDto
    {
        public int Id { get; set; }
        public string Number { get; set; } = "";
        public int Floor { get; set; }
        public int RoomTypeId { get; set; }
        public string RoomTypeName { get; set; } = "";
        public int Capacity { get; set; }
        public decimal PricePerNight { get; set; }
        public bool IsActive { get; set; }
    }

    public class SaveRoomDto
    {
        [Required]
        public string Number { get; set; } = "";

        public int Floor { get; set; }

        [Range(1, int.MaxValue)]
        public int RoomTypeId { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
