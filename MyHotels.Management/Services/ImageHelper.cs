using Microsoft.AspNetCore.Components.Forms;

namespace MyHotels.Management.Services;

public static class ImageHelper
{
    public const long MaxFileSizeBytes = 2 * 1024 * 1024; // 2 MB

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpg", ".jpeg", ".png", ".webp"
    };

    public static async Task<(byte[]? Bytes, string? FileName, string? Error)> ReadImageAsync(IBrowserFile file)
    {
        var extension = Path.GetExtension(file.Name);
        if (string.IsNullOrWhiteSpace(extension) || !AllowedExtensions.Contains(extension))
        {
            return (null, null, "Only .jpg, .jpeg, .png, and .webp images are allowed.");
        }

        if (file.Size > MaxFileSizeBytes)
        {
            return (null, null, "Image size must not exceed 2 MB.");
        }

        await using var stream = file.OpenReadStream(MaxFileSizeBytes);
        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream);

        return (memoryStream.ToArray(), Path.GetFileName(file.Name), null);
    }

    public static string? ToDataUrl(byte[]? imageBytes, string? fileName)
    {
        if (imageBytes is null || imageBytes.Length == 0)
            return null;

        var mimeType = Path.GetExtension(fileName)?.ToLowerInvariant() switch
        {
            ".png" => "image/png",
            ".webp" => "image/webp",
            _ => "image/jpeg"
        };

        return $"data:{mimeType};base64,{Convert.ToBase64String(imageBytes)}";
    }
}