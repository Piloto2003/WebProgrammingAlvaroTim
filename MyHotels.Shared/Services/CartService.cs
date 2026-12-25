using MyHotels.Contracts;

namespace MyHotels.Shared.Services;

public sealed record CartLine(AccommodationDto Room, int Quantity)
{
    public decimal PerNight => Room.PricePerNight * Quantity;
}

public sealed class CartService
{
    private readonly Dictionary<int, CartLine> lines = new();
    public IReadOnlyCollection<CartLine> Items => lines.Values;
    public int? HotelId => lines.Values.FirstOrDefault()?.Room.HotelId;
    public int Count => lines.Values.Sum(x => x.Quantity);
    public decimal PerNight => lines.Values.Sum(x => x.PerNight);
    public event Action? Changed;

    // A null return means success. Checkout must validate stock and price again on the server.
    public string? Add(AccommodationDto room, int quantity = 1)
    {
        if (HotelId is int hotel && hotel != room.HotelId)
            return "One hotel per booking. Empty your basket before changing hotels.";
        var existing = lines.GetValueOrDefault(room.Id)?.Quantity ?? 0;
        if (!CheckoutLimits.ValidAmount(room.PricePerNight))
            return "This room has an invalid rate. Please refresh the catalog.";
        if (!CheckoutLimits.ValidQuantity(quantity) || existing > CheckoutLimits.MaxQuantity - quantity)
            return $"Choose between 1 and {CheckoutLimits.MaxQuantity} units of each room type.";
        if (quantity > room.AvailableUnits - existing)
            return "That quantity is unavailable.";
        lines[room.Id] = new CartLine(room, existing + quantity);
        Changed?.Invoke();
        return null;
    }

    public void Decrease(int id)
    {
        if (!lines.TryGetValue(id, out var line)) return;
        if (line.Quantity == 1) lines.Remove(id);
        else lines[id] = line with { Quantity = line.Quantity - 1 };
        Changed?.Invoke();
    }

    public void Clear() { lines.Clear(); Changed?.Invoke(); }
}
