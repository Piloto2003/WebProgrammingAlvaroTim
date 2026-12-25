using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using MyHotels.Contracts;
using MyHotels.Data;
using MyHotels.Data.Entities;
using MyHotels.Data.Constants;

namespace MyHotels.API.Repositories;

public sealed record StockRoom(int Id, int HotelId, int Capacity, decimal Price);
public sealed record Occupied(int Id, DateOnly Start, DateOnly End, int Quantity);

public sealed class BookingRepository(ApplicationDbContext db)
{
    public Task<IDbContextTransaction> Begin(CancellationToken ct) =>
        db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);

    // All checkout requests for the same property queue before reading the inventory.
    public async Task<bool> LockHotel(int hotelId, CancellationToken ct)
    {
        var resource = $"MyHotels:checkout:{hotelId}";
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync($@"
                DECLARE @result int;
                EXEC @result = sys.sp_getapplock @Resource={resource}, @LockMode='Exclusive',
                    @LockOwner='Transaction', @LockTimeout=5000;
                IF @result < 0 THROW 51001, 'Booking busy', 1;", ct);
            return true;
        }
        catch (Microsoft.Data.SqlClient.SqlException ex) when (ex.Number == 51001) { return false; }
    }

    public Task<int?> FindHotel(int id, CancellationToken ct) =>
        db.Set<Accommodation>().Where(a => a.Id == id).Select(a => (int?)a.HotelId).SingleOrDefaultAsync(ct);

    public Task<List<StockRoom>> Rooms(int[] ids, CancellationToken ct) =>
        (from a in db.Set<Accommodation>()
         join h in db.Set<Hotel>() on a.HotelId equals h.Id
         join c in db.Set<Category>() on a.CategoryId equals c.Id
         where ids.Contains(a.Id) && h.IsActive && c.IsActive && a.IsActive && a.IsAvailableForBooking
         select new StockRoom(a.Id, a.HotelId, a.AvailableUnits, a.PricePerNight)).ToListAsync(ct);

    public Task<List<Occupied>> Overlaps(int[] ids, DateOnly start, DateOnly end, CancellationToken ct) =>
        (from i in db.Set<ReservationItem>()
         join r in db.Set<Reservation>() on i.ReservationId equals r.Id
         where ids.Contains(i.AccommodationId) && r.Status != ReservationStatus.Rejected
            && r.CheckInDate < end && r.CheckOutDate > start
         select new Occupied(i.AccommodationId, r.CheckInDate, r.CheckOutDate, i.Quantity)).ToListAsync(ct);

    public async Task Save(Reservation reservation, CancellationToken ct)
    {
        db.Set<Reservation>().Add(reservation);
        await db.SaveChangesAsync(ct);
    }

    public Task<List<BookingReceipt>> Mine(string client, CancellationToken ct) =>
        db.Set<Reservation>().Where(r => r.UserId == client).OrderByDescending(r => r.CreatedAt)
            .Select(r => new BookingReceipt(r.Id, r.HotelId, r.CheckInDate, r.CheckOutDate,
                r.TotalAmount, r.Status, r.IsPaid)).ToListAsync(ct);
}
