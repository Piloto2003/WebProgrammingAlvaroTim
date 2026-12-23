using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using MyHotels.API.Errors;
using MyHotels.Contracts;
using MyHotels.Data;
using MyHotels.Data.Identity;

namespace MyHotels.API.Services;

public sealed record JwtSettings(string Issuer, string Audience, SymmetricSecurityKey Key);

public sealed class AuthService(UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles,
    SignInManager<ApplicationUser> signIn, ApplicationDbContext db, JwtSettings settings)
{
    public const string Client = "Client";

    public async Task<Resultado<AccountDto>> Register(RegisterRequest request, CancellationToken ct)
    {
        if (!await roles.RoleExistsAsync(Client))
            return Resultado<AccountDto>.Fail(503, CodigosErro.Setup, "Client role has not been seeded.");

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim(), Email = request.Email.Trim(),
            FirstName = request.FirstName.Trim(), LastName = request.LastName.Trim(),
            MobilePhone = request.MobilePhone.Trim(), TaxId = request.TaxId.Trim(),
            Status = "Pending", RegisteredAt = DateTime.UtcNow
        };

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var created = await users.CreateAsync(user, request.Password);
        if (!created.Succeeded)
            return Resultado<AccountDto>.Fail(400, CodigosErro.Invalid,
                "Check your registration details, email and password requirements.");

        var assigned = await users.AddToRoleAsync(user, Client);
        if (!assigned.Succeeded)
            return Resultado<AccountDto>.Fail(500, "registration_failed", "Unable to register client.");
        await transaction.CommitAsync(ct);
        return Resultado<AccountDto>.Ok(new AccountDto(user.Id, user.Status));
    }

    public async Task<Resultado<TokenDto>> Login(LoginRequest request)
    {
        var user = await users.FindByEmailAsync(request.Email.Trim());
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, request.Password, true)).Succeeded)
            return Resultado<TokenDto>.Fail(401, CodigosErro.Credentials, "Invalid credentials or locked account.");
        if (user.Status != "Active" || !await users.IsInRoleAsync(user, Client) ||
            await users.GetTwoFactorEnabledAsync(user))
            return Resultado<TokenDto>.Fail(403, CodigosErro.Forbidden, "Client sign-in is unavailable.");

        var expires = DateTime.UtcNow.AddMinutes(30);
        var token = new JwtSecurityToken(settings.Issuer, settings.Audience,
            new[] { new Claim("sub", user.Id), new Claim("role", Client),
                new Claim("jti", Guid.NewGuid().ToString()) },
            expires: expires, signingCredentials: new SigningCredentials(settings.Key, SecurityAlgorithms.HmacSha256));
        return Resultado<TokenDto>.Ok(new TokenDto(new JwtSecurityTokenHandler().WriteToken(token), expires));
    }
}
