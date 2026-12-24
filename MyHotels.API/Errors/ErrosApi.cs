using Microsoft.AspNetCore.Mvc;

namespace MyHotels.API.Errors;

public static class CodigosErro
{
    public const string Invalid = "invalid_request";
    public const string Credentials = "invalid_credentials";
    public const string Forbidden = "client_access_denied";
    public const string Missing = "not_found";
    public const string Setup = "client_role_missing";
}

public record Resultado<T>(T? Value, int Status, string? Code, string? Message) where T : class
{
    public static Resultado<T> Ok(T value) => new(value, 200, null, null);
    public static Resultado<T> Fail(int status, string code, string message) =>
        new(null, status, code, message);
}

public static class ErrosApi
{
    public static IActionResult ToResponse<T>(this Resultado<T> result) where T : class =>
        result.Value is not null ? new OkObjectResult(result.Value) :
        new ObjectResult(new ProblemDetails
        {
            Status = result.Status, Title = result.Message,
            Extensions = { ["code"] = result.Code }
        }) { StatusCode = result.Status, ContentTypes = { "application/problem+json" } };
}
