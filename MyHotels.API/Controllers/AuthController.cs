using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MyHotels.API.Errors;
using MyHotels.API.Services;
using MyHotels.Contracts;

namespace MyHotels.API.Controllers;

[ApiController, Route("api/auth")]
public sealed class AuthController(AuthService service) : ControllerBase
{
    /// <summary>Create a pending client. Staff must approve the account in Management.</summary>
    [HttpPost("register"), AllowAnonymous, ProducesResponseType(typeof(AccountDto), 200)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken ct) =>
        (await service.Register(request, ct)).ToResponse();

    [HttpPost("login"), AllowAnonymous, ProducesResponseType(typeof(TokenDto), 200)]
    public async Task<IActionResult> Login(LoginRequest request) =>
        (await service.Login(request)).ToResponse();

    [HttpGet("me"), Authorize(Roles = AuthService.Client)]
    public AccountDto Me() => new(User.FindFirst("sub")!.Value, "Active");
}
