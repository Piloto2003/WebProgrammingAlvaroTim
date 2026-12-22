using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using MyHotels.Data.Constants;
using MyHotels.Data.Identity;

namespace MyHotels.Data.Entities;

public class Reservation : IValidatableObject
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int HotelId { get; set; }
    public Hotel Hotel { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public DateOnly CheckInDate { get; set; }

    public DateOnly CheckOutDate { get; set; }

    [Required]
    [StringLength(30)]
    public string Status { get; set; } = ReservationStatus.Pending;

    public bool IsPaid { get; set; }

    public DateTime? PaidAt { get; set; }

    public DateTime? DispatchedAt { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0, 99999999.99)]
    public decimal TotalAmount { get; set; }

    public ICollection<ReservationItem> Items { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CheckOutDate <= CheckInDate)
        {
            yield return new ValidationResult(
                "Check-out date must be after the check-in date.",
                [nameof(CheckOutDate)]);
        }
    }
}