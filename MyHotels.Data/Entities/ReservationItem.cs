using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MyHotels.Data.Entities;

public class ReservationItem
{
    public int Id { get; set; }

    public int ReservationId { get; set; }
    public Reservation Reservation { get; set; } = null!;

    public int AccommodationId { get; set; }
    public Accommodation Accommodation { get; set; } = null!;

    [Range(1, 100, ErrorMessage = "Quantity must be at least 1.")]
    public int Quantity { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0.01, 99999999.99)]
    public decimal UnitPricePerNight { get; set; }
}