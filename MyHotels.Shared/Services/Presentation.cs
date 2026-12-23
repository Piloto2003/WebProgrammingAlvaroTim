using System.Globalization;

namespace MyHotels.Shared.Services;

public static class Presentation
{
    public static string Euros(decimal amount) => amount.ToString("C", CultureInfo.GetCultureInfo("en-IE"));
    public static string? Photo(byte[]? bytes)
    {
        if (bytes is not { Length: > 3 }) return null;
        var type = bytes[0] switch
        {
            0xff => "jpeg", 0x89 => "png", 0x47 => "gif", 0x52 => "webp", _ => null
        };
        return type is null ? null : $"data:image/{type};base64,{Convert.ToBase64String(bytes)}";
    }
}
