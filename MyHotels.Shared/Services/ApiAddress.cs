using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace MyHotels.Shared.Services;

public static class ApiAddress
{
    private const string Local = "https://localhost:7215/";

    public static string Default
    {
        get
        {
#if DEBUG
            using var source = typeof(ApiAddress).Assembly.GetManifestResourceStream("MyHotels.DevTunnel");
            if (source is not null)
            {
                using var reader = new StreamReader(source);
                var setting = reader.ReadToEnd().Trim();
                if (setting == "local") return Local;
                if (TunnelChecks.TryRoot(setting, out var tunnel)) return tunnel.AbsoluteUri;
                throw new InvalidOperationException("Run the TunnelQA setup again or reset the debug tunnel.");
            }
#endif
            return Local;
        }
    }

    public static IServiceCollection AddMyHotels(this IServiceCollection services, string url)
    {
        if (!Uri.TryCreate(url.TrimEnd('/') + "/", UriKind.Absolute, out var root)
            || root.Scheme != Uri.UriSchemeHttps || root.Query.Length > 0 || root.Fragment.Length > 0)
            throw new ArgumentException("Expected an HTTPS base URL for MyHotels.API.");

        services.AddAuthorizationCore();
        services.AddScoped(_ =>
        {
            var http = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                BaseAddress = root, Timeout = TimeSpan.FromSeconds(20)
            };
            http.DefaultRequestHeaders.Add(TunnelChecks.Header, "true");
            return http;
        });
        services.AddScoped<ApiClient>();
        services.AddScoped<CatalogClient>();
        services.AddScoped<AuthClient>();
        services.AddScoped<JwtAuthStateProvider>();
        services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<JwtAuthStateProvider>());
        services.AddScoped<CartService>();
        services.AddScoped<BookingClient>();
        return services;
    }
}
