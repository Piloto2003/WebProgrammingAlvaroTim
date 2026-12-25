using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using MyHotels.Contracts;

namespace MyHotels.Shared.Services;

public sealed class ApiException(string message, HttpStatusCode? status = null) : Exception(message)
{
    public HttpStatusCode? Status { get; } = status;
}

public sealed class ApiClient(HttpClient http)
{
    internal async Task<T> Send<T>(string route, object? body = null, string? token = null,
        CancellationToken ct = default) where T : class
    {
        if (!route.StartsWith("api/", StringComparison.Ordinal))
            throw new ArgumentException("Expected a relative API route.");
        using var request = new HttpRequestMessage(body is null ? HttpMethod.Get : HttpMethod.Post, route);
        if (body is not null) request.Content = JsonContent.Create(body);
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        try
        {
            using var response = await http.SendAsync(request, ct);
            if ((int)response.StatusCode is >= 300 and < 400 ||
                response.Content.Headers.ContentType?.MediaType == "text/html")
                throw new ApiException("The server returned a web page. Check the API URL and Dev Tunnel access.");
            if (!response.IsSuccessStatusCode)
            {
                string message = response.StatusCode switch
                {
                    HttpStatusCode.Unauthorized => "Invalid credentials or expired session.",
                    HttpStatusCode.Forbidden => "Your client account must be active to sign in.",
                    HttpStatusCode.NotFound => "No matching stay was found.",
                    _ => $"API request failed ({(int)response.StatusCode})."
                };
                if (response.StatusCode != HttpStatusCode.Unauthorized && response.Content.Headers.ContentType?.MediaType == "application/problem+json"
                    && (int)response.StatusCode < 500)
                {
                    var problem = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: ct);
                    if (problem.ValueKind == JsonValueKind.Object && problem.TryGetProperty("title", out var title)
                        && title.ValueKind == JsonValueKind.String) message = title.GetString() ?? message;
                }
                throw new ApiException(message, response.StatusCode);
            }
            return await response.Content.ReadFromJsonAsync<T>(cancellationToken: ct)
                ?? throw new ApiException("The API returned no data.");
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        { throw new ApiException("The API timed out. Please try again."); }
        catch (HttpRequestException)
        { throw new ApiException("Cannot reach MyHotels.API. Check the API address and HTTPS certificate."); }
        catch (JsonException)
        { throw new ApiException("Unexpected API response. Check the tunnel URL and access settings."); }
    }
}

public sealed class CatalogClient(ApiClient api)
{
    public Task<HotelDto[]> Hotels(CancellationToken ct = default) =>
        api.Send<HotelDto[]>("api/hotels", ct: ct);
    public Task<CategoryDto[]> Categories(int? hotelId, CancellationToken ct = default) =>
        api.Send<CategoryDto[]>("api/categories" + (hotelId is null ? "" : $"?hotelId={hotelId}"), ct: ct);
    public Task<AccommodationDto[]> Rooms(int? hotelId, int? categoryId, int page, CancellationToken ct = default)
    {
        var route = $"api/accommodations?page={page}&pageSize=12";
        if (hotelId is not null) route += $"&hotelId={hotelId}";
        if (categoryId is not null) route += $"&categoryId={categoryId}";
        return api.Send<AccommodationDto[]>(route, ct: ct);
    }
    public Task<AccommodationDto> Detail(int id, CancellationToken ct = default) =>
        api.Send<AccommodationDto>($"api/accommodations/{id}", ct: ct);
    public async Task<AccommodationDto?> Featured(CancellationToken ct = default)
    {
        try { return await api.Send<AccommodationDto>("api/accommodations/featured", ct: ct); }
        catch (ApiException ex) when (ex.Status == HttpStatusCode.NotFound) { return null; }
    }
}

public sealed class AuthClient(ApiClient api, JwtAuthStateProvider session)
{
    public Task<AccountDto> Register(RegisterRequest request, CancellationToken ct = default) =>
        api.Send<AccountDto>("api/auth/register", request, ct: ct);

    public async Task<AccountDto> Login(LoginRequest request, CancellationToken ct = default)
    {
        var jwt = await api.Send<TokenDto>("api/auth/login", request, ct: ct);
        var account = await api.Send<AccountDto>("api/auth/me", token: jwt.AccessToken, ct: ct);
        if (account.Status != "Active" || jwt.ExpiresAtUtc <= DateTime.UtcNow)
            throw new ApiException("This session is not active.");
        session.Start(jwt, account.Id, request.Email);
        return account;
    }

    public async Task<AccountDto> Me(CancellationToken ct = default)
    {
        var token = session.AccessToken ?? throw new ApiException("Please sign in first.");
        try { return await api.Send<AccountDto>("api/auth/me", token: token, ct: ct); }
        catch (ApiException ex) when (ex.Status is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
        {
            if (session.AccessToken == token) Logout();
            throw;
        }
    }

    public void Logout() => session.Logout();
}
