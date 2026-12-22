using System.ComponentModel.DataAnnotations;

namespace MyHotels.Data.Entities;

public class Category
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Category name is required.")]
    [StringLength(100)]
    public string Name { get; set; } = string.Empty;

    [Range(0, 1000, ErrorMessage = "Display order must be between 0 and 1000.")]
    public int DisplayOrder { get; set; }

    [StringLength(200)]
    public string? ImageFileName { get; set; }

    public byte[]? Image { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<Accommodation> Accommodations { get; set; } = [];
}