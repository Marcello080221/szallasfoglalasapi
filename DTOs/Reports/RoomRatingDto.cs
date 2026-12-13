namespace SzallasfoglalasAPI.DTOs.Reports
{
    public class RoomRatingDto
    {
        public int RoomId { get; set; }
        public string RoomNumber { get; set; } = "";
        public int ReviewCount { get; set; }
        public double? AverageRating { get; set; }
    }
}
