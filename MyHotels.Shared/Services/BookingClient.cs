using MyHotels.Contracts;
using System.Net;

namespace MyHotels.Shared.Services;

public sealed class BookingClient(ApiClient api, JwtAuthStateProvider session)
{
    public Task<BookingReceipt[]> Mine(CancellationToken ct = default) =>
        Send<BookingReceipt[]>("api/reservations/mine", null, ct);

    public Task<BookingReceipt> Checkout(CheckoutRequest request) =>
        Send<BookingReceipt>("api/reservations", request, CancellationToken.None);

    private async Task<T> Send<T>(string route, object? body, CancellationToken ct) where T : class
    {
        if (session.AccessToken is not { } token)
        {
            session.Logout();
            throw new ApiException("Please sign in again.", HttpStatusCode.Unauthorized);
        }
        try { return await api.Send<T>(route, body, token, ct); }
        catch (ApiException ex) when (ex.Status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            if (session.AccessToken == token) session.Logout();
            throw new ApiException("Sign in with an active client account.", ex.Status);
        }
    }
}
