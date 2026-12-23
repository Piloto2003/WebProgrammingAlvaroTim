using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using MyHotels.Contracts;

namespace MyHotels.Shared.Services;

// One in-memory session per Web circuit or BlazorWebView. The API validates the JWT via /me.
public sealed class JwtAuthStateProvider : AuthenticationStateProvider, IDisposable
{
    private static AuthenticationState Anonymous() => new(new ClaimsPrincipal(new ClaimsIdentity()));
    private readonly object gate = new();
    private AuthenticationState state = Anonymous();
    private TokenDto? current;
    private System.Threading.Timer? expiry;

    internal string? AccessToken
    {
        get { lock (gate) return current is { } t && t.ExpiresAtUtc > DateTime.UtcNow ? t.AccessToken : null; }
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        lock (gate) return Task.FromResult(AccessToken is null ? Anonymous() : state);
    }

    internal void Start(TokenDto jwt, string id, string email)
    {
        lock (gate)
        {
            expiry?.Dispose();
            current = jwt;
            var identity = new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, id), new Claim(ClaimTypes.Name, email),
                new Claim(ClaimTypes.Role, "Client")
            }, "Bearer");
            state = new AuthenticationState(new ClaimsPrincipal(identity));
            var delay = jwt.ExpiresAtUtc - DateTime.UtcNow;
            expiry = new System.Threading.Timer(_ => End(jwt), null,
                delay > TimeSpan.Zero ? delay : TimeSpan.Zero, Timeout.InfiniteTimeSpan);
        }
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void Logout() => End(null);

    private void End(TokenDto? expected)
    {
        lock (gate)
        {
            if (expected is not null && !ReferenceEquals(expected, current)) return;
            expiry?.Dispose();
            expiry = null;
            current = null;
            state = Anonymous();
        }
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void Dispose() { lock (gate) expiry?.Dispose(); }
}
