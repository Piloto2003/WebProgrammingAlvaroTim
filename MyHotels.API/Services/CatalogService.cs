using MyHotels.API.Errors;
using MyHotels.API.Repositories;
using MyHotels.Contracts;

namespace MyHotels.API.Services;

public sealed class CatalogService(CatalogRepository repository)
{
    public Task<List<HotelDto>> Hotels(CancellationToken ct) => repository.GetHotels(ct);
    public Task<List<CategoryDto>> Categories(int? hotel, CancellationToken ct) =>
        repository.GetCategories(hotel, ct);
    public Task<List<AccommodationDto>> Rooms(int? hotel, int? category, int page, int size, CancellationToken ct) =>
        repository.GetRooms(hotel, category, page, size, ct);
    public async Task<Resultado<AccommodationDto>> Room(int? id, CancellationToken ct)
    {
        var dto = id is int key ? await repository.Find(key, ct) : await repository.Featured(ct);
        return dto is null
            ? Resultado<AccommodationDto>.Fail(404, CodigosErro.Missing, "No bookable accommodation found.")
            : Resultado<AccommodationDto>.Ok(dto);
    }
}
