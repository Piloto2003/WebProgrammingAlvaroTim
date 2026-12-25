using System.Text.Json;

namespace MyHotels.Shared.Services;

public sealed record ProbeResult(string Name, bool Passed, string Detail);

public static class TunnelChecks
{
    public const string Header = "X-Tunnel-Skip-AntiPhishing-Page";

    // Only the operator's own public Microsoft HTTPS tunnel may be saved by the setup tool.
    public static bool TryRoot(string input, out Uri root)
    {
        root = null!;
        if (!Uri.TryCreate(input.Trim(), UriKind.Absolute, out var u) ||
            u.Scheme != Uri.UriSchemeHttps || !u.IsDefaultPort || u.UserInfo.Length != 0 ||
            u.Query.Length != 0 || u.Fragment.Length != 0 ||
            !u.IdnHost.EndsWith(".devtunnels.ms", StringComparison.OrdinalIgnoreCase) ||
            u.AbsolutePath.TrimEnd('/') is not ("" or "/swagger" or "/swagger/index.html" or "/health"))
            return false;
        root = new Uri(u.GetLeftPart(UriPartial.Authority) + "/");
        return true;
    }

    private static bool Id(JsonElement x, string property = "id") =>
        x.ValueKind == JsonValueKind.Object && x.TryGetProperty(property, out var id)
        && id.ValueKind == JsonValueKind.Number && id.TryGetInt32(out var n) && n > 0;
    private static bool Catalog(JsonElement body) => body.ValueKind == JsonValueKind.Array
        && body.GetArrayLength() > 0 && body.EnumerateArray().All(item =>
            Id(item) && item.TryGetProperty("name", out var n) && n.ValueKind == JsonValueKind.String);
    private static bool Room(JsonElement item) => Id(item) && Id(item, "hotelId") && Id(item, "categoryId")
        && item.TryGetProperty("pricePerNight", out var p) && p.ValueKind == JsonValueKind.Number
        && p.TryGetDecimal(out var price) && price > 0;

    // These are anonymous, read-only probes. A 401 is success only for a protected route.
    public static async Task<List<ProbeResult>> Run(HttpClient http, CancellationToken ct = default)
    {
        var results = new List<ProbeResult>();
        async Task<bool> Probe(string route, int expected, Func<JsonElement, bool>? valid = null)
        {
            void Record(bool ok, string detail) => results.Add(new(route, ok, detail));
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, route);
                request.Headers.Add(Header, "true");
                request.Headers.Accept.ParseAdd("application/json");
                using var response = await http.SendAsync(request, ct);
                var status = (int)response.StatusCode;
                var type = response.Content.Headers.ContentType?.MediaType;
                if (status is >= 300 and < 400 || type == "text/html")
                {
                    Record(false, "Redirect or HTML. Check the tunnel URL, access and profile.");
                    return false;
                }
                if (status != expected)
                {
                    Record(false, $"HTTP {status}, expected {expected}");
                    return false;
                }
                if (valid is not null)
                {
                    using var data = JsonDocument.Parse(await response.Content.ReadAsByteArrayAsync(ct));
                    if (!valid(data.RootElement))
                    {
                        Record(false, $"HTTP {status}, unexpected or empty data. Check demo records.");
                        return false;
                    }
                }
                Record(true, $"HTTP {status}");
                return true;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            { Record(false, "Timed out. Check the API and tunnel."); }
            catch (HttpRequestException)
            { Record(false, "Connection error. Check HTTPS, server and network."); }
            catch (JsonException) { Record(false, "Invalid JSON. Verify the API address."); }
            return false;
        }
        if (!await Probe("health", 200, x => x.ValueKind == JsonValueKind.Object &&
            x.TryGetProperty("status", out var value) && value.ToString() == "ok")) return results;

        await Probe("api/hotels", 200, Catalog);
        await Probe("api/categories", 200, Catalog);
        await Probe("api/accommodations?pageSize=1", 200, x => Catalog(x) && Room(x[0]));
        await Probe("api/accommodations/featured", 200, Room);
        await Probe("api/accommodations?page=0", 400);
        await Probe("api/auth/me", 401);
        await Probe("api/reservations/mine", 401);
        return results;
    }
}
