using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class VenueConfiguration : IEntityTypeConfiguration<Venue>
{
    public void Configure(EntityTypeBuilder<Venue> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.Address).HasMaxLength(255);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.District).HasMaxLength(100);
        builder.Property(x => x.Phone).HasMaxLength(100);
        builder.Property(x => x.Email).HasMaxLength(100);
        builder.Property(x => x.TimeZoneId).HasMaxLength(100);
        builder.Property(x => x.WifiName).HasMaxLength(100);
        builder.Property(x => x.WifiPassword).HasMaxLength(100);
        builder.Property(x => x.SuspensionReason).HasMaxLength(1000);
        builder.Property(x => x.PhotoUrls).HasJsonListConversion();

        // Many-to-many: the VenueAmenities join table has only VenueId and AmenityId
        builder.HasMany(x => x.Amenities)
            .WithMany()
            .UsingEntity(
                "VenueAmenities",
                r => r.HasOne(typeof(Amenity)).WithMany().HasForeignKey("AmenityId"),
                l => l.HasOne(typeof(Venue)).WithMany().HasForeignKey("VenueId"));
    }
}
