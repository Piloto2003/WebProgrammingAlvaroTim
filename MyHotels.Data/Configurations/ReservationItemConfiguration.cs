using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHotels.Data.Entities;

namespace MyHotels.Data.Configurations;

public class ReservationItemConfiguration : IEntityTypeConfiguration<ReservationItem>
{
    public void Configure(EntityTypeBuilder<ReservationItem> builder)
    {
        builder.ToTable(t =>
        {
            t.HasCheckConstraint("CK_ReservationItems_Quantity", "[Quantity] > 0");
            t.HasCheckConstraint("CK_ReservationItems_Price", "[UnitPricePerNight] > 0");
        });

        builder.HasOne(ri => ri.Reservation)
            .WithMany(r => r.Items)
            .HasForeignKey(ri => ri.ReservationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(ri => ri.Accommodation)
            .WithMany(a => a.ReservationItems)
            .HasForeignKey(ri => ri.AccommodationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}