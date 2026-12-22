using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MyHotels.Data.Entities;
using MyHotels.Data.Identity;

namespace MyHotels.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Address> Addresses => Set<Address>();
    public DbSet<Hotel> Hotels => Set<Hotel>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<AvailabilityMode> AvailabilityModes => Set<AvailabilityMode>();
    public DbSet<Accommodation> Accommodations => Set<Accommodation>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<ReservationItem> ReservationItems => Set<ReservationItem>();
    public DbSet<Favorite> Favorites => Set<Favorite>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);
    }
}