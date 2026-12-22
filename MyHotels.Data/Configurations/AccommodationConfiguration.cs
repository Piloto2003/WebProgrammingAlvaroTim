using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHotels.Data.Entities;

namespace MyHotels.Data.Configurations;

public class AccommodationConfiguration : IEntityTypeConfiguration<Accommodation>
{
    public void Configure(EntityTypeBuilder<Accommodation> builder)
    {
        builder.HasIndex(a => new { a.HotelId, a.Name }).IsUnique();

        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Accommodations_Price", "[PricePerNight] > 0");
            t.HasCheckConstraint("CK_Accommodations_Units", "[AvailableUnits] >= 0");
            t.HasCheckConstraint("CK_Accommodations_BookableWithStock",
                "[IsAvailableForBooking] = 0 OR [AvailableUnits] > 0");
        });

        builder.HasOne(a => a.Hotel)
            .WithMany(h => h.Accommodations)
            .HasForeignKey(a => a.HotelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Category)
            .WithMany(c => c.Accommodations)
            .HasForeignKey(a => a.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.AvailabilityMode)
            .WithMany(m => m.Accommodations)
            .HasForeignKey(a => a.AvailabilityModeId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}