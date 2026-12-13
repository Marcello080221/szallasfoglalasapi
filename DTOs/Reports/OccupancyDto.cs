namespace SzallasfoglalasAPI.DTOs.Reports
{
    public class OccupancyDto
    {
        public string RoomTypeName { get; set; } = "";
        public int TotalRooms { get; set; }
        public int OccupiedRooms { get; set; }
        public double OccupancyPercent { get; set; }
    }
}
