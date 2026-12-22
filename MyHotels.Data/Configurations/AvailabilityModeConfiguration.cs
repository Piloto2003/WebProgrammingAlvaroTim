using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MyHotels.Data.Entities;

namespace MyHotels.Data.Configurations;

public class AvailabilityModeConfiguration : IEntityTypeConfiguration<AvailabilityMode>
{
    public void Configure(EntityTypeBuilder<AvailabilityMode> builder)
    {
        builder.HasIndex(m => m.Name).IsUnique();
    }
}