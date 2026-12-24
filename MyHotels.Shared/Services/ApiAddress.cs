using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace MyHotels.Shared.Services;

public static class ApiAddress
{
    // For a physical device or emulator, replace this with the API's HTTPS Dev Tunnel root.
    public const string Default = "https://localhost:7215/";

    public static IServiceCollection AddMyHotels(this IServiceCollection services, string url)
    {
        if (!Uri.TryCreate(url.TrimEnd('/') + "/", UriKind.Absolute, out var root)
            || root.Scheme != Uri.UriSchemeHttps || root.Query.Length > 0 || root.Fragment.Length > 0)
            throw new ArgumentException("Expected an HTTPS base URL for MyHotels.API.");

        services.AddAuthorizationCore();
        services.AddScoped(_ =>
        {
            var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
            {
                BaseAddress = root, Timeout = TimeSpan.FromSeconds(20)
            };
            http.DefaultRequestHeaders.Add("X-Tunnel-Skip-AntiPhishing-Page", "true");
            return http;
        });
        services.AddScoped<ApiClient>();
        services.AddScoped<CatalogClient>();
        services.AddScoped<AuthClient>();
        services.AddScoped<JwtAuthStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());
        services.AddScoped<CartService>();
        return services;
    }
}
