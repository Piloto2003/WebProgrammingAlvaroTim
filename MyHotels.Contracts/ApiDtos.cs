using System.ComponentModel.DataAnnotations;

namespace MyHotels.Contracts;

public record HotelDto(int Id, string Name, string PropertyType, int StarRating,
    string Location, string? Description, byte[]? Image);
public record CategoryDto(int Id, string Name, byte[]? Image);
public record AccommodationDto(int Id, string Name, string? Description, int HotelId,
    int CategoryId, decimal PricePerNight, int MaxGuests, int AvailableUnits,
    bool IsPromotion, bool IsFeatured, byte[]? Image);

public record RegisterRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MinLength(6), MaxLength(128)] string Password,
    [Required, MaxLength(60)] string FirstName,
    [Required, MaxLength(60)] string LastName,
    [Required, MaxLength(20)] string TaxId,
    [Required, Phone, MaxLength(20)] string MobilePhone);
public record LoginRequest(
    [Required, EmailAddress, MaxLength(256)] string Email,
    [Required, MaxLength(128)] string Password);
public record AccountDto(string Id, string Status);
public record TokenDto(string AccessToken, DateTime ExpiresAtUtc);
