using System.ComponentModel.DataAnnotations;
using MyHotels.Data.Identity;

namespace MyHotels.Data.Entities;

public class Favorite
{
    public int Id { get; set; }

    [Required]
    public string UserId { get; set; } = string.Empty;
    public ApplicationUser User { get; set; } = null!;

    public int AccommodationId { get; set; }
    public Accommodation Accommodation { get; set; } = null!;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}