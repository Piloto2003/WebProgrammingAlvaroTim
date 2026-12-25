using MyHotels.API.Errors;
using MyHotels.API.Repositories;
using MyHotels.Contracts;
using MyHotels.Data.Entities;
using MyHotels.Data.Constants;

namespace MyHotels.API.Services;

public sealed class BookingService(BookingRepository bookings)
{
    public Task<List<BookingReceipt>> Mine(string user, CancellationToken ct) => bookings.Mine(user, ct);

    private static Resultado<BookingReceipt> Error(string title, int status = 400) =>
        Resultado<BookingReceipt>.Fail(status, status == 409 ? "booking_conflict" : "invalid_checkout", title);

    // Stays occupy [arrival, departure). Use peak simultaneous occupancy, not the
    // sum of reservations that touch different nights of the requested stay.
    public static long Peak(IEnumerable<Occupied> stays, DateOnly start, DateOnly end)
    {
        var changes = new SortedDictionary<int, long>();
        foreach (var stay in stays)
        {
            int from = Math.Max(stay.Start.DayNumber, start.DayNumber);
            int to = Math.Min(stay.End.DayNumber, end.DayNumber);
            if (from >= to) continue;
            changes[from] = changes.GetValueOrDefault(from) + stay.Quantity;
            changes[to] = changes.GetValueOrDefault(to) - stay.Quantity;
        }
        long current = 0, peak = 0;
        foreach (long delta in changes.Values)
        {
            current += delta;
            peak = Math.Max(current, peak);
        }
        return peak;
    }

    public async Task<Resultado<BookingReceipt>> Checkout(string user, CheckoutRequest request, CancellationToken ct)
    {
        var start = request.CheckInDate;
        var end = request.CheckOutDate;
        int nights = end.DayNumber - start.DayNumber;
        if (start < DateOnly.FromDateTime(DateTime.Today) || nights < 1)
            return Error("Choose a valid arrival and a later departure.");
        if (!request.ConfirmSimulatedPayment) return Error("Confirm the simulated payment first.");
        if (request.Items is not { Length: > 0 } ||
            request.Items.Any(x => x is null || x.AccommodationId <= 0 || !CheckoutLimits.ValidQuantity(x.Quantity)))
            return Error($"Choose 1 to {CheckoutLimits.MaxQuantity} units of each room type.");
        var ids = request.Items.Select(x => x.AccommodationId).ToArray();
        if (ids.Distinct().Count() != ids.Length) return Error("Duplicate room lines are not allowed.");

        int? property = await bookings.FindHotel(ids[0], ct);
        if (property is not int hotel) return Error("This room is no longer available.", 409);

        await using var tx = await bookings.Begin(ct);
        if (!await bookings.LockHotel(hotel, ct)) return Error("Hotel is busy. Please try again.", 409);
        var rooms = await bookings.Rooms(ids, ct);
        if (rooms.Count != ids.Length) return Error("A selected room is no longer bookable.", 409);
        if (rooms.Any(x => x.HotelId != hotel)) return Error("All rooms must belong to one hotel.");

        var stock = rooms.ToDictionary(x => x.Id);
        var stays = (await bookings.Overlaps(ids, start, end, ct)).ToLookup(x => x.Id);
        var now = DateTime.UtcNow;
        var booking = new Reservation
        {
            UserId = user, HotelId = hotel, CheckInDate = start, CheckOutDate = end,
            CreatedAt = now, Status = ReservationStatus.Pending, IsPaid = true, PaidAt = now
        };
        decimal total = 0;
        foreach (var line in request.Items)
        {
            var room = stock[line.AccommodationId];
            if (!CheckoutLimits.ValidAmount(room.Price) || line.ExpectedUnitPrice != room.Price)
                return Error("A rate has changed. Remove the room and add it again from the catalog.", 409);
            if (Peak(stays[room.Id], start, end) + line.Quantity > room.Capacity)
                return Error("Insufficient rooms for these dates. Change dates or reduce the quantity.", 409);
            total += room.Price * line.Quantity * nights;
            if (!CheckoutLimits.ValidAmount(total))
                return Error("The total exceeds the amount allowed for a single reservation.");
            booking.Items.Add(new ReservationItem
            {
                AccommodationId = room.Id, Quantity = line.Quantity, UnitPricePerNight = room.Price
            });
        }
        booking.TotalAmount = total;
        await bookings.Save(booking, ct);
        await tx.CommitAsync(ct);
        return Resultado<BookingReceipt>.Ok(new BookingReceipt(booking.Id, hotel, start, end,
            total, booking.Status, booking.IsPaid));
    }
}
