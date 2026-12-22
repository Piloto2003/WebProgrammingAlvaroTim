using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyHotels.Data.Entities;

public class Accommodation : IValidatableObject
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Accommodation name is required.")]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Description is required.")]
    [StringLength(500)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "decimal(10,2)")]
    [Range(0.01, 99999999.99, ErrorMessage = "Price per night must be greater than zero.")]
    public decimal PricePerNight { get; set; }

    [Range(1, 20, ErrorMessage = "Maximum guests must be between 1 and 20.")]
    public int MaxGuests { get; set; } = 2;

    [Range(0, 10000, ErrorMessage = "Available units cannot be negative.")]
    public int AvailableUnits { get; set; }

    public bool IsActive { get; set; } = true;

    public bool IsAvailableForBooking { get; set; } = true;

    public bool IsPromotion { get; set; }

    public bool IsFeatured { get; set; }

    [StringLength(200)]
    public string? ImageFileName { get; set; }

    public byte[]? Image { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a hotel.")]
    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;

    public int? AvailabilityModeId { get; set; }
    public AvailabilityMode? AvailabilityMode { get; set; }

    public ICollection<ReservationItem> ReservationItems { get; set; } = [];
    public ICollection<Favorite> Favorites { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsAvailableForBooking && AvailableUnits <= 0)
        {
            yield return new ValidationResult(
                "An accommodation with 0 available units cannot be marked available for booking.",
                [nameof(IsAvailableForBooking)]);
        }
    }
}