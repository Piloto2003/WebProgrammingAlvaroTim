using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyHotels.API.Errors;
using MyHotels.API.Services;
using MyHotels.Contracts;

namespace MyHotels.API.Controllers;

[ApiController, AllowAnonymous, Route("api")]
public sealed class CatalogController(CatalogService service) : ControllerBase
{
    [HttpGet("hotels")]
    public Task<List<HotelDto>> Hotels(CancellationToken ct) => service.Hotels(ct);

    [HttpGet("categories")]
    public Task<List<CategoryDto>> Categories([Range(1,int.MaxValue)] int? hotelId, CancellationToken ct) =>
        service.Categories(hotelId, ct);

    /// <summary>Catalog stock only. Date-specific availability must be checked at checkout.</summary>
    [HttpGet("accommodations")]
    public Task<List<AccommodationDto>> Rooms([Range(1,int.MaxValue)] int? hotelId,
        [Range(1,int.MaxValue)] int? categoryId, CancellationToken ct,
        [Range(1,1000000)] int page = 1, [Range(1,50)] int pageSize = 12) =>
        service.Rooms(hotelId, categoryId, page, pageSize, ct);

    [HttpGet("accommodations/{id:int}"), ProducesResponseType(typeof(AccommodationDto), 200)]
    public async Task<IActionResult> Detail(int id, CancellationToken ct) =>
        (await service.Room(id, ct)).ToResponse();

    /// <summary>Prefer a random featured room, falling back to any bookable room.</summary>
    [HttpGet("accommodations/featured"), ProducesResponseType(typeof(AccommodationDto), 200)]
    public async Task<IActionResult> Featured(CancellationToken ct) =>
        (await service.Room(null, ct)).ToResponse();
}
