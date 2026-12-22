using Microsoft.AspNetCore.Identity;
using MyHotels.Data.Constants;
using MyHotels.Data.Entities;
using System.ComponentModel.DataAnnotations;
using System.Net;

namespace MyHotels.Data.Identity;

public class ApplicationUser : IdentityUser
{
    [StringLength(100)]
    public string? FirstName { get; set; }

    [StringLength(100)]
    public string? LastName { get; set; }

    [StringLength(20)]
    public string? TaxId { get; set; }

    [StringLength(20)]
    public string? MobilePhone { get; set; }

    public int? AddressId { get; set; }
    public Address? Address { get; set; }

    public byte[]? ProfileImage { get; set; }

    [Required]
    [StringLength(20)]
    public string Status { get; set; } = UserStatus.Pending;

    public DateTime RegisteredAt { get; set; } = DateTime.UtcNow;

    public ICollection<Reservation> Reservations { get; set; } = [];
    public ICollection<Favorite> Favorites { get; set; } = [];
}