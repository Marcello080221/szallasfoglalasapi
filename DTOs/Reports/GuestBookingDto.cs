namespace SzallasfoglalasAPI.DTOs.Reports
{
    public class GuestBookingDto
    {
        public int GuestId { get; set; }
        public string GuestName { get; set; } = "";
        public int BookingCount { get; set; }
    }
}
