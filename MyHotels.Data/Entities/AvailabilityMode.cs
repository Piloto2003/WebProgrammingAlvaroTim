using System.ComponentModel.DataAnnotations;

namespace MyHotels.Data.Entities;

public class AvailabilityMode
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [StringLength(250)]
    public string? Description { get; set; }

    public ICollection<Accommodation> Accommodations { get; set; } = [];
}