using MyHotels.Contracts;
using MyHotels.Shared.Services;
using MyHotels.Data.Entities;
using System.ComponentModel.DataAnnotations;
using MyHotels.API.Repositories;
using MyHotels.API.Services;

var start = new DateOnly(2027, 1, 1);
var end = start.AddDays(4);
Occupied Stay(int a, int b, int units) => new(1, start.AddDays(a), start.AddDays(b), units);
void Check(long expected, params Occupied[] entries)
{
    long actual = BookingService.Peak(entries, start, end);
    if (actual != expected) throw new Exception($"Expected {expected}, got {actual}.");
}

Check(0);
Check(0, Stay(-1, 0, 3), Stay(4, 6, 5));
Check(2, Stay(0, 2, 2), Stay(2, 4, 2));
Check(5, Stay(-1, 3, 2), Stay(2, 6, 3));
Check(6, Stay(-3, 7, 1), Stay(1, 3, 2), Stay(2, 4, 3));
var random = new Random(27);
for (var sample = 0; sample < 10000; sample++)
{
    var stays = Enumerable.Range(0, random.Next(20)).Select(_ =>
    {
        int from = random.Next(-8, 8);
        return Stay(from, from + random.Next(1, 12), random.Next(1, 9));
    }).ToArray();
    long expected = Enumerable.Range(0, 4).Select(n => start.AddDays(n))
        .Max(day => stays.Where(s => s.Start <= day && day < s.End).Sum(s => (long)s.Quantity));
    Check(expected, stays);
}
Console.WriteLine("PASS: 5 fixed and 10,000 randomized peak occupancy checks.");

void Verify(bool ok, string description)
{
    if (!ok) throw new Exception(description);
}

bool ValidEntity(object entity) =>
    Validator.TryValidateObject(entity, new ValidationContext(entity), new List<ValidationResult>(), true);

foreach (var quantity in new[] { -1, 0, 1, 99, 100, 101, int.MaxValue })
{
    var item = new ReservationItem { Quantity = quantity, UnitPricePerNight = 125 };
    Verify(ValidEntity(item) == CheckoutLimits.ValidQuantity(quantity), $"Quantity mismatch at {quantity}");
}
foreach (var price in new[] { 0m, 0.01m, 1m, 99_999_999.99m, 100_000_000m })
{
    var item = new ReservationItem { Quantity = 1, UnitPricePerNight = price };
    Verify(ValidEntity(item) == CheckoutLimits.ValidAmount(price), $"Rate mismatch at {price}");
}
var reservation = new Reservation { UserId = "test", CheckInDate = start, CheckOutDate = end, TotalAmount = CheckoutLimits.MaxAmount };
Verify(ValidEntity(reservation), "Maximum amount should be valid.");
reservation.TotalAmount += 0.01m;
Verify(!ValidEntity(reservation) && !CheckoutLimits.ValidAmount(reservation.TotalAmount), "Reject total over decimal(10,2).");
reservation.TotalAmount = 100;
reservation.CheckOutDate = start;
Verify(!ValidEntity(reservation), "Check-out must be later than check-in.");
Verify(!CheckoutLimits.ValidAmount(0.001m), "Reject fractional cents.");
var room = new AccommodationDto(1, "Twin", null, 1, 1, 125, 2, 200, false, false, null);
var cart = new CartService();
Verify(cart.Add(room, 3) is null && cart.PerNight * 2 == 750m, "Two-night price mismatch.");
Verify(cart.Add(room with { HotelId = 2, Id = 2 }) is not null, "Reject second hotel.");
Verify(cart.Add(room, 97) is null && cart.Add(room) is not null && cart.Count == 100, "Enforce cap on repeated additions.");
cart.Clear();
Verify(cart.Add(room with { AvailableUnits = 1 }, 2) is not null && cart.Count == 0, "Reject insufficient capacity.");
Console.WriteLine("PASS: checkout bounds, entity annotations, dates, room capacity, single hotel and cart totals.");
