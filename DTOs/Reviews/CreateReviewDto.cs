using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.Reviews
{
    public class CreateReviewDto
    {
        [Range(1, int.MaxValue)]
        public int BookingId { get; set; }

        [Range(1, 5)]
        public int Rating { get; set; }

        public string? Comment { get; set; }
    }
}
