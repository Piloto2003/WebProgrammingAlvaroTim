using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyHotels.API.Errors;
using MyHotels.API.Services;
using MyHotels.Contracts;

namespace MyHotels.API.Controllers;

[ApiController, Route("api/reservations"), Authorize(Roles = AuthService.Client)]
public sealed class ReservationsController(BookingService bookings) : ControllerBase
{
    /// <summary>Validate inventory and record a simulated payment. Staff confirmation is separate.</summary>
    [HttpPost, ProducesResponseType(typeof(BookingReceipt), 200)]
    public async Task<IActionResult> Checkout(CheckoutRequest request, CancellationToken ct)
    {
        var client = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(client)) return Unauthorized();
        return (await bookings.Checkout(client, request, ct)).ToResponse();
    }

    /// <summary>Return only the signed-in client's reservations, newest first.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<BookingReceipt>>> Mine(CancellationToken ct)
    {
        var client = User.FindFirst("sub")?.Value;
        if (string.IsNullOrEmpty(client)) return Unauthorized();
        return await bookings.Mine(client, ct);
    }
}
