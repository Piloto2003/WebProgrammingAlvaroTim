using System.Linq.Expressions;
using MyHotels.Contracts;
using MyHotels.Data.Entities;

namespace MyHotels.API.Mappers;

public static class CatalogMapper
{
    public static readonly Expression<Func<Hotel, HotelDto>> HotelProjection =
        h => new HotelDto(h.Id, h.Name, h.PropertyType, h.StarRating, h.Location, h.Description, h.Image);
    public static readonly Expression<Func<Category, CategoryDto>> CategoryProjection =
        c => new CategoryDto(c.Id, c.Name, c.Image);
    public static readonly Expression<Func<Accommodation, AccommodationDto>> RoomProjection =
        a => new AccommodationDto(a.Id, a.Name, a.Description, a.HotelId, a.CategoryId,
            a.PricePerNight, a.MaxGuests, a.AvailableUnits, a.IsPromotion, a.IsFeatured, a.Image);
}
