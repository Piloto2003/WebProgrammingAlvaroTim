using Microsoft.EntityFrameworkCore;
using MyHotels.API.Mappers;
using MyHotels.Contracts;
using MyHotels.Data;
using MyHotels.Data.Entities;

namespace MyHotels.API.Repositories;

public sealed class CatalogRepository(ApplicationDbContext db)
{
    private IQueryable<Hotel> Hotels => db.Set<Hotel>().AsNoTracking().Where(h => h.IsActive);
    private IQueryable<Category> Categories => db.Set<Category>().AsNoTracking().Where(c => c.IsActive);
    private IQueryable<Accommodation> Rooms =>
        from a in db.Set<Accommodation>().AsNoTracking()
        join h in Hotels on a.HotelId equals h.Id
        join c in Categories on a.CategoryId equals c.Id
        where a.IsActive && a.IsAvailableForBooking && a.AvailableUnits > 0
        select a;

    public Task<List<HotelDto>> GetHotels(CancellationToken ct) =>
        Hotels.OrderBy(h => h.Name).Select(CatalogMapper.HotelProjection).ToListAsync(ct);

    public Task<List<CategoryDto>> GetCategories(int? hotelId, CancellationToken ct)
    {
        var query = Categories;
        if (hotelId is int hotel)
        {
            var ids = Rooms.Where(a => a.HotelId == hotel).Select(a => a.CategoryId);
            query = query.Where(c => ids.Contains(c.Id));
        }
        return query.OrderBy(c => c.DisplayOrder).ThenBy(c => c.Name)
            .Select(CatalogMapper.CategoryProjection).ToListAsync(ct);
    }

    public Task<List<AccommodationDto>> GetRooms(int? hotelId, int? categoryId, int page, int size, CancellationToken ct)
    {
        var query = Rooms;
        if (hotelId is int hotel) query = query.Where(a => a.HotelId == hotel);
        if (categoryId is int category) query = query.Where(a => a.CategoryId == category);
        return query.OrderBy(a => a.Name).ThenBy(a => a.Id).Skip((page - 1) * size)
            .Take(size).Select(CatalogMapper.RoomProjection).ToListAsync(ct);
    }

    public Task<AccommodationDto?> Find(int id, CancellationToken ct) =>
        Rooms.Where(a => a.Id == id).Select(CatalogMapper.RoomProjection).SingleOrDefaultAsync(ct);

    public Task<AccommodationDto?> Featured(CancellationToken ct)
    {
        var ranked = Rooms.OrderByDescending(a => a.IsFeatured);
        // SQL Server uses NEWID per row. The SQLite test provider translates Random instead.
        var shuffled = db.Database.IsSqlServer()
            ? ranked.ThenBy(_ => Guid.NewGuid())
            : ranked.ThenBy(_ => EF.Functions.Random());
        return shuffled.Select(CatalogMapper.RoomProjection).FirstOrDefaultAsync(ct);
    }
}
