using CoWorkingHub.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CoWorkingHub.Data.Configurations;

public class VenueApplicationConfiguration : IEntityTypeConfiguration<VenueApplication>
{
    public void Configure(EntityTypeBuilder<VenueApplication> builder)
    {
        builder.Property(x => x.Name).HasMaxLength(100);
        builder.Property(x => x.Description).HasMaxLength(4000);
        builder.Property(x => x.Address).HasMaxLength(255);
        builder.Property(x => x.City).HasMaxLength(100);
        builder.Property(x => x.District).HasMaxLength(100);
        builder.Property(x => x.Phone).HasMaxLength(100);
        builder.Property(x => x.Email).HasMaxLength(100);
        builder.Property(x => x.ReviewNote).HasMaxLength(2000);
        builder.Property(x => x.PhotoUrls).HasJsonListConversion();

        // Many-to-many: the VenueApplicationAmenities join table has only VenueApplicationId and AmenityId
        builder.HasMany(x => x.Amenities)
            .WithMany()
            .UsingEntity(
                "VenueApplicationAmenities",
                r => r.HasOne(typeof(Amenity)).WithMany().HasForeignKey("AmenityId"),
                l => l.HasOne(typeof(VenueApplication)).WithMany().HasForeignKey("VenueApplicationId"));

        // Two separate relationships to User: the applicant and the admin who reviews the application
        builder.HasOne(x => x.Applicant).WithMany().HasForeignKey(x => x.ApplicantId);
        builder.HasOne(x => x.ReviewedBy).WithMany().HasForeignKey(x => x.ReviewedById);
    }
}
