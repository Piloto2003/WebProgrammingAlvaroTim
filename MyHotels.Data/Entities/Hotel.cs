using System.ComponentModel.DataAnnotations;
using MyHotels.Data.Constants;

namespace MyHotels.Data.Entities;

public class Hotel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hotel name is required.")]
    [StringLength(120)]
    public string Name { get; set; } = string.Empty;

    [Required]
    [StringLength(30)]
    public string PropertyType { get; set; } = PropertyTypes.Hotel;

    [Range(1, 5, ErrorMessage = "Star rating must be between 1 and 5.")]
    public int StarRating { get; set; } = 4;

    [Required(ErrorMessage = "Location is required.")]
    [StringLength(150)]
    public string Location { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [StringLength(200)]
    public string? ImageFileName { get; set; }

    public byte[]? Image { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Accommodation> Accommodations { get; set; } = [];
    public ICollection<Reservation> Reservations { get; set; } = [];
}