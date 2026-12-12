using System.ComponentModel.DataAnnotations;

namespace SzallasfoglalasAPI.DTOs.Reviews
{
    public class ReviewQueryDto : IValidatableObject
    {
        [Range(1, int.MaxValue, ErrorMessage = "Az oldalszám legalább 1 legyen.")]
        public int Page { get; set; } = 1;

        [Range(1, 100, ErrorMessage = "Az oldalméret 1 és 100 között legyen.")]
        public int PageSize { get; set; } = 10;

        [Required(ErrorMessage = "A rendezési mező nem lehet üres.")]
        [RegularExpression("(?i)^(id|rating|createdAt)$", ErrorMessage = "A rendezési mező id, rating vagy createdAt lehet.")]
        public string SortBy { get; set; } = "id";

        public bool SortDescending { get; set; } = false;

        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if ((Page - 1L) * PageSize > int.MaxValue)
            {
                yield return new ValidationResult("A megadott oldalmérethez túl nagy az oldalszám.", new[] { nameof(Page) });
            }
        }
    }
}
