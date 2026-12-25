namespace MyHotels.Contracts;

public sealed record CheckoutItem(int AccommodationId, int Quantity, decimal ExpectedUnitPrice);
public sealed record CheckoutRequest(DateOnly CheckInDate, DateOnly CheckOutDate,
    CheckoutItem[] Items, bool ConfirmSimulatedPayment);
public sealed record BookingReceipt(int Id, int HotelId, DateOnly CheckInDate, DateOnly CheckOutDate,
    decimal TotalAmount, string Status, bool IsPaid);

// These are the bounds of ReservationItem and the decimal(10,2) columns in Data.
// Keep the public contract independent of EF Core and the server entities.
public static class CheckoutLimits
{
    public const int MaxQuantity = 100;
    public const decimal MaxAmount = 99_999_999.99m;

    public static bool ValidQuantity(int quantity) => quantity is >= 1 and <= MaxQuantity;

    public static bool ValidAmount(decimal amount) =>
        amount is >= 0.01m and <= MaxAmount && decimal.Round(amount, 2) == amount;
}
