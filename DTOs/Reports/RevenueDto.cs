namespace SzallasfoglalasAPI.DTOs.Reports
{
    public class RevenueDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public int BookingCount { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}
